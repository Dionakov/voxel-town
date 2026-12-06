# Part 8: Saving and Loading

**Act I: The world**. Previous: Part 7, Fog and the final look. Next: Part 9,
Items and inventory.

---

## Goal

Dig a hole, build a tower, quit. Come back tomorrow: same world, same hole,
same tower, same time of day, and you're standing where you left, looking
where you looked. The save is tiny: a few kilobytes, not the 150 MB of block
data your loaded chunks take.

**Why this matters for the game:** from now on, every system makes state the
player expects to keep: the inventory (Part 9), construction sites (13),
villagers (15), research (20). This part sets the rules they'll all follow:
**save what the player did, not what the game can recompute**, and **every
save says which version wrote it**.

**What you'll learn**
- **The one hard idea: the world is the generator plus the edits.** You save
  the edits, never the chunks. Every chunk, padding included, must come back
  as generator + edits, even when it's being generated on another thread at
  the moment you edit next to it.
- Sparse data: storing only what differs
- File formats in Godot: JSON for what you read, binary for what's big, and
  never Resources loaded from a save
- Safe writes: a crash during a save mustn't destroy the previous save
- Versioned saves and migrations, and why a terrain change is a save-format
  change

**Time:** 3 evenings, 6 steps. 8.2 and 8.3 are the hard ones; 8.4 to 8.6 are
mostly plumbing.

---

## Where you are

- Edits only live in `ChunkEntry.data`, and `ChunkMap.remove()` drops the
  entry. So **edits are already lost today** when a chunk unloads: dig, fly
  35 chunks away, come back, the hole is gone. With `load_radius` 32 you
  rarely notice. Fix it in memory first (8.1–8.3), then on disk (8.4).
- `ChunkMap.set_block()` writes the block in its chunk and in the padding of
  up to 7 neighbors, and skips neighbors that have no data yet. Your comment
  there: *"Known gap: a neighbor still generating gets the original block in
  its padding"*. That's 8.3.
- `GenerateAndMesh.run()` calls `terrain_generator.generate(chunk_position)`
  on a worker. Above and below the terrain, `generate()` returns the
  **shared** `empty_chunk` and `stone_chunk`.
- `ChunkEntry.data` is never modified in place (copy, edit, replace), so a
  job can hold a snapshot without a `Mutex`. You'll reuse that trick.
- `World.terrain_seed` is an export (0), and the generator is built in
  `World._ready()`. A loaded world must pick the seed **before** that, but
  `Main._ready()` runs after its children's. That's 8.5.
- Other state to save: `TimeOfDay.day` and `time_of_day`; the player's
  position and `is_fly_mode`; the look angles on `FirstPersonCamera`
  (`horizontal_angle`, `vertical_angle`), which `Main._teleport_player()`
  already sets.
- Block ids come from the `id` in each `.tres` in `blocks/`. Each
  `BlockType` also has a `name`.

---

## 8.1 Edits that outlive their chunk

**Why.** Before writing a file, the edits need a home that isn't the chunk.
Chunks come and go; edits must stay.

**How it works.**

```
what you see   =   generator(seed, position)   +   edits
(150 MB)           (0 bytes: recomputed)            (a few KB)
```

(150 MB: π · 32² ≈ 3,200 columns × 8 layers × 18³ bytes. Only block data,
no meshes.)

An **edit store**: for each chunk that has edits, a small dictionary
*local block index → block id*. It's **sparse**: a chunk nobody touched has
no entry at all.

- **Who owns it:** `ChunkMap`. Every edit already goes through its
  `set_block()`. Entries come and go; the store stays.
- **Only the owner records.** An edit on a chunk border is stored once, in
  the chunk that owns the block. The copies in the neighbors' padding are
  derived from it, never stored. One truth.
- **The key:** an index from 0 to 4095 over the 16³ chunk. Not
  `ChunkData.coords_to_index()`, which indexes the 18³ padded array. Two
  index spaces: name your helpers so you can't mix them up.

**Your turn**
1. Add the store to `ChunkMap`: `Dictionary[Vector3i, Dictionary]`, chunk
   position → {local index: block id}.
2. Record the edit in `set_block()`. Add a small helper for local position
   → local index (and back: you'll need it in 8.2).
3. Treat each inner dictionary like `ChunkEntry.data`: never modify it in
   place. Copy, change, replace. (Why: 8.2.)
4. Temporarily set `load_radius` to 4. Dig a hole, fly 8 chunks away, come
   back.

**Check:** the hole is still gone (nothing applies the store yet), but print
the store: your edits are there, with the right count per chunk.

**Think:** break a stone, then place a stone back in the same spot. Is that
still an edit? What should the store say? (Hint: the first time a position
is edited, the block in the chunk *is* the generated one.)

---

## 8.2 Generated with the edits

**Why.** A chunk must come back from its job already edited. Applying the
edits after the job would mesh every edited chunk twice.

**How it works.** The job runs on a worker, and your rule from Part 3 (top
of `chunk_job.gd`): the worker only reads inputs set before it starts. So the
job gets a **snapshot** of the edits it needs, taken on the main thread when
it's queued.

Which edits does a chunk need? Its own, plus the neighbors' edits that fall
in its padding:

```
     neighbor at -x         this chunk
 ... 13  14  15 │ 0   1  ...  15 │
                ↓
            -1 │ 0   1  ...  15 │ 16
           padding              padding

 the neighbor's local x = 15  is  this chunk's x = -1
```

It's the conversion from `set_block()`, `local - offset * CHUNK_SIZE`, the
other way round. Up to 27 chunks to look at, but nearly all have no edits:
one dictionary lookup each, then skip.

Because the inner dictionaries are replaced, never changed (8.1), the
snapshot is just **references**: no copy, no `Mutex`. Same trick as
`ChunkEntry.data`.

**Your turn**
1. `ChunkMap`: a function that returns the edits a chunk needs: its own and
   its 26 neighbors', as references. Something the job can read without
   asking `ChunkMap` again.
2. Give it to the `GenerateAndMesh` job when the streamer queues it.
3. In `run()`, after `generate()`: apply the chunk's own edits, and the
   neighbors' edits that land in -1..16 on every axis. Then mesh.
4. Use `ChunkData.set_block()`: it keeps `air_count` and `is_enclosed` right.

**Check:** with `load_radius` 4: dig, fly away, come back. The hole is there
and its edges are right: no missing faces, no wrong AO where the hole meets
a neighbor chunk. Try it on a chunk border and on a corner where 4 chunks
meet (chunk outline on). Build a tower into the sky too.

<details><summary>Stuck?</summary>

The hole is fine but the tower is gone, or a block appears in the sky
everywhere at once? Every chunk above the terrain is the same `empty_chunk`
object. Never edit the generator's result in place without knowing it's
yours: `duplicate()` it first.
</details>

**Think:** an edit at the very corner of a chunk, how many chunks' padding
contain it? How many snapshots must carry it?

---

## 8.3 The edit nobody saw

**Why.** Your known gap. You edit a block on the border between chunk A
(loaded) and chunk B (generating). `set_block()` skips B: no data. B's job
took its snapshot before the edit. B arrives with the old block in its
padding: a missing face, or a window into the void, until B unloads.

**How it works.**

```
main    queue B (snapshot S0) ─── edit on A|B border ─── apply B's result
worker              run B with S0 ──────────────────────┘
                                         B's padding: the old block ✗
```

The edit isn't lost: it's in the store. B only needs to know that its result
is older than the store.

| When an edit touches a generating neighbor | Cost |
|---|---|
| **Mark it stale.** When its result arrives, apply the store's edits to that data on the main thread, then re-mesh it | A few re-meshes, only for edits on a border while the neighbor loads |
| Cancel its job and queue a new one | Simple, but wastes the work, and a player spamming edits can keep a chunk from ever finishing |

The first one fits your pipeline: workers only produce, the main thread
fixes up and decides.

**Your turn**
1. Reproduce it first. `World.artificial_job_delay_ms = 300`, stand near the
   edge of the loaded area, and edit blocks on the border of the last loaded
   chunks as the next ones load. (Or extend `debug/world_race_test.tscn`.)
2. In `ChunkMap.set_block()`: a neighbor that exists but has no data gets
   marked.
3. In `ChunkPresenter._on_chunk_loaded()`: if the entry is marked, apply its
   edits from the store to the result's data, and make sure it gets
   re-meshed (your dirty set).

**Check:** with the 300 ms delay, every border edit next to a loading chunk
shows up correctly. Delete the "Known gap" comment. Delay back to 0.

<details><summary>Stuck?</summary>

Applying the edits on the main thread can hit the same trap as 8.2: whose
data is it? It might be `empty_chunk` again.
</details>

---

## 8.4 Writing it down

**Why.** The store is now the whole truth about what the player changed.
Time to put it in a file, along with the rest of the state.

**How it works.**

**Where:** `user://`, one folder per world: `user://worlds/<name>/`.
(Project → Open User Data Folder shows it.)

**What:** two files.

| File | Contents | Format | Why |
|---|---|---|---|
| `world.json` | format version, seed, day and time, player, block names | JSON | Readable: you'll open it when something's wrong |
| `edits.bin` | the edit store | `FileAccess.store_var()` | The big one, never read by hand |

| Format | API | Watch out |
|---|---|---|
| JSON | `JSON.stringify()`, `JSON.parse_string()` | Every number comes back as a `float`. No `Vector3`: write `[x, y, z]` |
| Godot binary | `store_var()`, `get_var()` | Keep `allow_objects` false. Only Godot can read it |
| Resource (`.tres`) | `ResourceSaver` | A `.tres` can contain a script: loading a save someone shared runs their code. Not for saves |

**Block names, not ids.** Ids come from your `.tres` files. Remove or renumber
one and every saved id points at the wrong block. Save the list of block
names in id order (a **palette**). On load, map *saved id → current id* by
name.

**Safe writes.** A crash halfway through writing leaves half a file, and the
previous save is gone too. Instead: write `x.tmp`, rename the old `x` to
`x.bak`, then rename `x.tmp` to `x` (`DirAccess.rename_absolute()`). A rename
is nearly instant. On load, if `x` is missing or unreadable, try `x.bak`.

**When:**
- a quicksave key;
- an autosave every few minutes (`Timer`), only if something changed;
- on quit: set `get_tree().auto_accept_quit = false`, and on
  `NOTIFICATION_WM_CLOSE_REQUEST` in `_notification()`, save, then
  `get_tree().quit()`.

Careful: the editor's **Stop** button kills the game. No notification, no
save. That's why the quicksave and the autosave matter while you develop.

**Who:** a `WorldSave` class that knows the files and formats; nothing else
does. `Main` collects the state from `World`, `TimeOfDay`, `Player` and the
camera, and hands it over. `WorldSave` gets the store, not the `ChunkMap`.

```gdscript
var file: FileAccess = FileAccess.open(path, FileAccess.WRITE)
if file == null:
	push_error("Can't write %s: %s" % [path, error_string(FileAccess.get_open_error())])
	return
file.store_var(edits)
```

**Your turn**
1. `WorldSave` with a save and a load function. Decide the shape of the data
   between `Main` and `WorldSave`: a small typed class, or a `Dictionary`.
2. `World`: get and set the edit store (through `ChunkMap`).
3. A `debug_quicksave` action, the autosave `Timer`, the quit handling.
4. Print the time a save takes and the size of each file.

**Check:** `world.json` opens in a text editor and shows the right seed, time
and position. After digging a room, `edits.bin` is a few KB and the save
takes well under a frame.

**Think:** JSON numbers are doubles, which hold integers exactly up to 2⁵³.
What range can your seed have? What would happen to a 64-bit one?

---

## 8.5 Loading, in the right order

**Why.** Loading is saving in reverse, but the order matters: the seed
before the generator, the edits before the first chunk job, the player
before the first scan.

**How it works.**

```mermaid
flowchart TD
  A[Main._ready] --> B{save exists?}
  B -- no --> C[random seed, default time, spawn column]
  B -- yes --> D[WorldSave.load]
  C --> E[World.setup: seed, edits]
  D --> E
  E --> F[TimeOfDay: day, time]
  F --> G[Player: position, look, fly mode]
  G --> H[World.start: player's block]
```

Today `World` builds its generator in `_ready()` from an export: it can't
know about the save. Move that into a function `Main` calls. `Main._ready()`
running after its children is exactly what you want here: everything exists,
nothing has started.

**Your turn**
1. A `World` setup function (seed, edits), called before `start()`. Make
   `start()` complain if setup didn't run.
2. `Main._ready()`: load or create, in the order above. A new world gets a
   random seed (`randi()`). The `terrain_seed` export goes, or becomes a
   debug override.
3. For development, exports on `Main`: `world_name`, and `start_fresh` (don't
   load; the next save overwrites).
4. If the saved position is inside a solid block, an edit didn't come back:
   `push_warning()` and lift the player. Don't hide the bug.

**Check:** dig, build, quicksave at sunset, quit. Start again: same place,
same direction, same sunset, same hole. Twice with `start_fresh`: two
different worlds.

---

## 8.6 Versions

**Why.** The game will change for months, and the save with it: an inventory
in Part 9, construction sites in 13, villagers in 15. Old saves must keep
loading, or at least fail clearly.

**How it works.**
- A `format_version` in `world.json`, read first. An older save goes through
  a chain of migrations, each small and never changed once written:

```
v1 ── migrate_1_to_2 ──► v2 ── migrate_2_to_3 ──► v3 (current)
```

- A save **newer** than the game: refuse, with a clear message. Never guess.
- **The terrain is part of the format.** You only save edits, so they sit on
  top of whatever the generator makes *today*. Change a noise or a biome
  curve, and your house floats or is buried.

| | Save edits only (yours) | Save whole chunks (Minecraft) |
|---|---|---|
| Save size | KB | MB to GB |
| You change the generator | Land moves under old edits | Only new land changes; seams between old and new |
| Code | Small | Region files, compression |

So: a `generator_version` too, bumped whenever the terrain changes. Part 3's
"same seed → same hash" becomes a **golden test**: write down the hash of a
few chunks for a fixed seed. When the test fails, the terrain changed: bump
the version, or undo the change.

**Your turn**
1. `format_version` and `generator_version` in `world.json`; load checks
   them before anything else.
2. Copy your current save folder out of `user://`: it's your v1 fixture.
3. Make a real v2 change. Suggestion: save the spawn point (today `Main`
   recomputes it from `spawn_column`; in Part 19, beds will move it). Write
   `migrate_1_to_2` that fills it in for old saves.
4. A test, in the style of `world_test.gd`, that loads the v1 fixture and
   checks the result.
5. The golden terrain test.
6. A different `generator_version`: decide what happens (refuse, or warn and
   load anyway). During development, warn-and-load is fine. Write down your
   decision.

**Check:** the v1 fixture loads in the v2 game, with a spawn point. A save
with `format_version` 99 is refused with a message, no crash. Change a noise
frequency: the golden test fails.

**Think:** Part 9 adds items, and the inventory is a list of items. Will you
save ids or names?

---

## Make it feel good

- **Show the save.** A small "Saving…" in a corner for half a second.
  Players don't trust a save they can't see.
- **Come back, really.** Loading facing north instead of where you looked is
  a small thing, but it's what makes coming back feel like coming back.
  Check the time doesn't flash noon for a frame either.

## Stretch goals

- **Compression.** `FileAccess.open_compressed()` with
  `COMPRESSION_ZSTD`. Measure the size and the time.
- **Save on a thread.** The snapshot is already cheap (references, 8.2):
  only the writing is slow.
- **Several worlds.** List the folders in `user://worlds/`. (The menu itself
  is Part 32.)
- **Region files.** If `edits.bin` grows past a few MB, split it by region
  (say 32 × 32 columns) and only rewrite the regions that changed.

## Done when…

- [ ] Edits survive unloading, on borders and corners too
- [ ] Border edits next to a generating chunk are never lost (tested with
      a 300 ms delay)
- [ ] `world.json` + `edits.bin`, written safely (tmp + bak), with a block
      palette
- [ ] Quicksave, autosave, save on quit
- [ ] Loading restores the seed, the edits, the day and time, the position,
      the look and the fly mode
- [ ] `format_version` with a tested 1 → 2 migration; `generator_version`
      and a golden terrain test
- [ ] Save time and file sizes measured
- [ ] Everything committed

**Next:** Part 9, Items and inventory. When you're done (or stuck), write
`next part`, `hint for 8.x` or `review 8.x` in the Ziva chat.
