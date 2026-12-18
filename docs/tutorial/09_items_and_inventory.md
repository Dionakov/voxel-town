# Part 9: Items and Inventory

**Act II: Alone in the wild**. Previous: Part 8, Saving and loading. Next:
Part 10, Gathering and tools.

---

## Goal

Break a block of stone: it's in your hotbar, with a count. Place it: the
count goes down. Run out: you can't place any more. Press **E**: a bag with
36 slots opens, and you move stacks around with the mouse, split them,
merge them. Quit and come back: your bag is as you left it.

**Why this matters for the game:** the inventory is the first piece of the
game that isn't the world. Everything in Act II and III runs through it:
tools (Part 10), crafting (11), the materials a construction site asks for
(13), what villagers carry (17). And it's the first real UI. This part sets
two rules they'll all follow: **things are defined once, as data**, and
**the UI only shows the game, it never is the game**.

**What you'll learn**
- **The one hard idea: one model, many views.** The inventory is plain data
  with rules (stacks never go over their limit, an empty slot is empty). The
  hotbar and the bag are two windows on it. They show it, and they *ask* it
  to change; they never change it themselves.
- Data-driven `Resource`s: an item is a `.tres` file, not code
- Definitions vs. instances: "stone" exists once; *32 stone in slot 4* is a
  stack
- Signals as the link between model and view
- Control nodes: containers, mouse filters, a scene reused 45 times

**Time:** 3 evenings, 6 steps. 9.2 and 9.5 are the hard ones; 9.1 and 9.6
are short.

---

## Where you are

- `Player` keeps `_selected_block: int`, set by `_select_block()` from the
  `hotbar_1`..`hotbar_3` actions (`hotbar_4` exists but does nothing).
  `_place_block()` places it for free, forever. `_break_block()` sets air and
  that's all: the block vanishes.
- `Player.new_selected_block` is connected to
  `DebugUi._on_player_new_selected_block()` (the "Selected block" line).
  It goes away in 9.3.
- `BlockRegistry` loads every `.tres` in `blocks/` with
  `ResourceLoader.list_directory()` and indexes them by `id`. You'll copy
  that pattern for items.
- Blocks: air, stone, dirt, grass, sand, snow. Their textures are layers of
  `blocks/spritesheet_tiles.png`, imported as a **2D array** (9 columns ×
  10 rows of 128 px tiles). A UI icon needs a plain `Texture2D`: that's in
  9.1.
- The HUD is a `CanvasLayer` with one `ColorRect` crosshair.
- The mouse: `FirstPersonCamera` frees it on `ui_cancel` and **captures it
  again on any click**. `Player._handle_input()` already ignores movement and
  clicks when the mouse isn't captured. In 9.5 the first is a problem, the
  second is a gift.
- Saving: `WorldSave.State`, `world.json` read with `.get(key, default)`, so
  a missing key in an old save just gets the default. You skipped 8.6
  (versions); 9.6 tells you when you'll miss it.

---

## 9.1 Items as data

**Why.** Before anything goes in a bag, the game needs to know what things
*are*: a name, an icon, how many fit in one slot, which block it places.

**How it works.** Two different things hide behind the word "item":

```
definition (one per kind, a .tres)        stack (many, in slots)
┌─────────────────────────────┐          ┌──────────────────┐
│ id: "stone"                 │◄─────────│ item  ●          │
│ display_name: "Stone"       │          │ count: 32        │
│ icon: ▦                     │          └──────────────────┘
│ max_stack: 64               │          ┌──────────────────┐
│ block: stone.tres           │◄─────────│ item  ●          │
└─────────────────────────────┘          │ count: 7         │
                                         └──────────────────┘
```

A loaded `.tres` is **shared**: every `load()` of `stone.tres` returns the
same object. So nothing that changes per slot (the count) can live on the
definition. Same idea as `BlockType` vs. the block ids in a chunk.

**The `id`.** A short, stable string you write by hand (`"stone"`), not the
file path and not a number. Saves (9.6) and recipes (Part 11) will point at
it. Move or rename the file: the `id` doesn't change.

**Item → block, never both ways.** An item that places a block points at its
`BlockType`. The block doesn't point back at the item: two `.tres` files
referencing each other is a cycle, and Godot can't load cycles reliably. The
registry builds the reverse lookup (block → item) when it loads. (In Part 10
"what a block drops" becomes its own data; for now a block drops its own
item.)

**Icons.** A PNG has **one** importer. `spritesheet_tiles.png` is a 2D array
for the chunk shader, so it can't also be a `Texture2D`. Copy it to
`items/icons/block_tiles.png` (imported as a normal texture), and give each
item an `AtlasTexture` that cuts one tile out of it. Tile *layer* `n` is at
column `n % 9`, row `n / 9`:

```
grass side = layer 43  →  column 43 % 9 = 7, row 43 / 9 = 4
region = Rect2(7 * 128, 4 * 128, 128, 128) = Rect2(896, 512, 128, 128)
```

**Your turn**

1. `items/item_definition.gd`: `class_name ItemDefinition extends Resource`,
   with `@export`s for `id` (a `StringName`), `display_name`, `icon`
   (`Texture2D`), `max_stack` (64), and `block` (`BlockType`, can be null:
   tools in Part 10 place nothing).
2. One `.tres` per block you can hold: stone, dirt, grass, sand, snow. In
   the inspector: Icon → New AtlasTexture → Atlas: your copied PNG → Edit
   Region.
3. `items/item_registry.gd`, like `BlockRegistry`: loads every `.tres` in
   `items/`, then `get_item(id) -> ItemDefinition` and
   `get_item_for_block(block_id) -> ItemDefinition` (null for air).
4. Two items with the same `id` is a bug in your data: `assert` it, like
   `BlockRegistry` does for block ids.

**Check:** print every item with its block's name. Each icon shows the right
tile in the inspector preview.

**Think:** grass drops grass here. In Minecraft it drops dirt. Where would
you put that rule so it's data, not an `if` in the player?

---

## 9.2 The inventory model

**Why.** The hard step. The inventory is a small set of rules, and every
bug in an inventory is a broken rule: a stack of 70, a slot with 0 items, the
same stack in two slots. Get the rules right in one class, with tests,
before any UI exists.

**How it works.**

```
slot:   0   1   2   3   4   5   6   7   8 │ 9  10  …  35
       ─────────── hotbar ───────────────┘ └──── bag ────┘
        ▦32  ·   ▩7  ·   ·   ·   ·   ·   ·   ▦64  ·  …
```

- A fixed array of 36 slots. Slots 0–8 are the hotbar, 9–35 the bag. One
  array, not two: moving a stack from the bag to the hotbar is just a move
  between indices.
- A slot is **empty** (null) or holds a **stack**: an item and a count from 1
  to `item.max_stack`. Never a stack of 0: when the count reaches 0, the slot
  becomes empty.
- **Adding** 20 stone when slot 0 has 50 and slot 9 has 64:

```
1. fill stacks of the same item, in slot order:  slot 0: 50 → 64 (14 used)
                                                 slot 9: full, skip
2. then empty slots, in slot order:              slot 1: 6
3. nothing left over → return 0
```

  If the bag is full, `add` returns what didn't fit. The caller decides
  what to do with it.
- **The model announces, it never calls.** It emits a signal,
  `slot_changed(index)`, and anything that cares listens. The model doesn't
  know a UI exists.

```gdscript
signal slot_changed(index: int)

func _set_slot(index: int, stack: ItemStack) -> void:
	_slots[index] = stack
	slot_changed.emit(index)
```

  Route *every* change through one function like this, and the UI can never
  miss one.

**Your turn**

1. `items/item_stack.gd`: `class_name ItemStack extends RefCounted`, with
   `item` and `count`. (RefCounted, not Resource: a stack is never a file.)
2. `items/inventory.gd`: `class_name Inventory extends RefCounted`. Slots,
   the signal, and: `get_slot(index)`, `add(item, count) -> int` (leftover),
   `remove_from_slot(index, count)`, `count_of(item) -> int`.
3. The hotbar selection: a `selected_slot` (0–8) and a
   `selected_slot_changed` signal. It's game state you'll save in 9.6, so it
   lives here, not in a UI node.
4. Tests, in the style of `world_test.gd` (`items/inventory_test.gd`): add to
   an empty inventory; add that fills a partial stack first; add more than
   `max_stack`; add to a full inventory (leftover); remove down to 0 (slot
   empty); `slot_changed` emitted once per changed slot (connect a lambda
   that appends to an array).

**Check:** all tests pass. Then a test you didn't plan: add 1 stone 200
times. Exactly 4 slots: 64, 64, 64, 8.

<details><summary>Stuck?</summary>

Two slots changing together when you only touched one? They hold the
**same** `ItemStack` object. When a stack goes somewhere new, give it a new
object (or move it and empty the old slot), never assign one object to two
slots.
</details>

**Think:** should `Inventory` be a `Node` (a child of `Player`) or a
`RefCounted` the player owns? What would each make easier, or harder, when a
villager gets an inventory in Part 17?

---

## 9.3 Break to get, place to spend

**Why.** Now the model plays. Breaking gives, placing costs: that one change
turns a sandbox into a survival game.

**How it works.**

```
break:  block id ──ItemRegistry──► item ──inventory.add()──► leftover?
place:  selected slot ──► stack? ──► item.block? ──► world.set_block()
                                                 ──► inventory.remove_from_slot()
```

- **Order matters.** Remove from the inventory only if the block was really
  placed (`_place_block()` can still refuse: the player is in the way).
- **Full bag.** `add()` returns a leftover. Simplest honest rule for now:
  the block breaks and the leftover is lost, with a message in the output.
  (Items lying on the ground are a stretch goal.)
- **Selection:** keys 1–9 and the mouse wheel. The wheel arrives as
  `InputEventMouseButton` with `MOUSE_BUTTON_WHEEL_UP` / `_DOWN`, and wraps
  around: from 8, down goes to 0.

**Your turn**

1. `Player` owns an `Inventory` (create it in `_ready()`, or let `Main` hand
   one over; you decide). Make it reachable: the HUD needs it in 9.4.
2. `_break_block()`: before setting air, read the block, find its item, add
   one.
3. `_place_block()`: place the selected slot's block, then remove one. An
   empty slot, or an item without a `block`, places nothing.
4. Replace `_selected_block` and `new_selected_block` with the inventory's
   selection. Add `hotbar_5`..`hotbar_9` (Project Settings → Input Map),
   and the wheel.
5. `DebugUi`: the "Selected block" line shows the selected stack instead
   (`Stone ×12`, or `empty`).
6. For development: a `starting_items` export on `Main` (an
   `Array[ItemDefinition]`, one full stack each) given to a **new** world
   only. Otherwise your first test of placing starts with digging.

**Check:** with F3 open: dig 3 dirt, select it, place 3. The fourth click
does nothing. The wheel goes round the 9 slots.

**Think:** a player holds "break" on grass with a full bag. What happens
with your rule? Is it what a player expects? Write down what you'd change
when items can lie on the ground.

---

## 9.4 The hotbar on screen

**Why.** The first view. It shows 9 slots, and it does nothing else.

**How it works.** One small scene for a slot, used everywhere a slot is
shown (9 here, 45 in 9.5):

```
ItemSlot (PanelContainer)          ← the frame; a StyleBox for "selected"
├── Icon (TextureRect)             ← expand_mode: ignore size, stretch: keep aspect centered
└── Count (Label)                  ← bottom right; hidden when count is 1
```

The hotbar asks nothing and changes nothing:

```
Inventory ──slot_changed(3)──────────► Hotbar ──► slots[3].show_stack(inventory.get_slot(3))
          ──selected_slot_changed(5)─► Hotbar ──► slots[5].set_selected(true)
```

When it appears, it draws all 9 slots once; after that, only what a signal
names.

**Containers** do the layout: an `HBoxContainer` for the row, anchored
bottom-center (Layout → Anchor preset), `separation` for the gaps. Don't
place slots by hand.

**Your turn**

1. `ui/item_slot.tscn` + script: `show_stack(stack: ItemStack)` (null =
   empty) and `set_selected(selected: bool)`. A fixed
   `custom_minimum_size`, say 56 × 56.
2. `ui/hotbar.tscn`: an `HBoxContainer` that instantiates 9 `ItemSlot`s in
   code, and a `bind(inventory: Inventory)` that connects the signals and
   draws everything once.
3. Put it in `HUD`. `Main` calls `bind()` with the player's inventory.
4. The selected slot: a different `StyleBoxFlat` (thicker, brighter border).

**Check:** break a block: its icon appears in the first empty slot. Place
until 0: the slot empties. Wheel: the frame moves. Nothing else in the code
calls `show_stack()` except the hotbar's signal handlers.

<details><summary>Stuck?</summary>

The icons are 128 × 128 and the slots blow up to that size? A
`TextureRect` asks its container for its texture's size by default. Set its
`expand_mode` to *Ignore Size*, and let the slot's minimum size decide.
</details>

---

## 9.5 The bag

**Why.** The second view, and the proof of the hard idea: the bag and the
hotbar show the **same** slots 0–8. Move a stack in the bag, and the hotbar
changes, without either knowing about the other.

**How it works.**

**The held stack.** Picking up a stack with the mouse takes it *out* of the
slots. Where is it while it's on the cursor? In the model, not in the UI:
`Inventory.held` (a stack or null). Close the bag with something held, and
the model puts it back with `add()`. Nothing can be lost in a UI node.

**Clicks are requests.** The bag turns a click into one call,
`inventory.click_slot(index, button)`, and the model applies the rules:

| Held | Slot | Left click | Right click |
|---|---|---|---|
| nothing | stack | pick it all up | pick up half (rounded up) |
| stack | empty | put it all down | put down one |
| stack | same item | merge, up to `max_stack` | put down one, if it fits |
| stack | other item | swap | swap |
| nothing | empty | nothing | nothing |

**Layout.**

```
┌───────────── BagScreen (Control, full rect, dark background) ────┐
│        ┌── Panel ────────────────────────────────┐               │
│        │  GridContainer, 9 columns: slots 9..35  │               │
│        │  ─────────────────────────────────────  │               │
│        │  HBoxContainer: slots 0..8              │               │
│        └─────────────────────────────────────────┘               │
│                                             ▦32  ← held stack,   │
└───────────────────────────────────────── follows the mouse ──────┘
```

**Mouse, three rules.**
- Open: `Input.mouse_mode = MOUSE_MODE_VISIBLE`. `Player` already stops
  moving and clicking when the mouse is free.
- `FirstPersonCamera` re-captures the mouse on *any* click while it's
  visible. With the bag open, that click was for the bag. The camera must
  know the bag is open (a flag, a signal, or a check: you decide where that
  knowledge lives).
- A click reaches a slot through its `gui_input` signal only if nothing on
  top takes it. The `Icon` and `Count` inside a slot, and the held stack
  following the mouse, must have `mouse_filter = MOUSE_FILTER_IGNORE`.

**Your turn**

1. `Inventory`: `held`, `click_slot(index, button)` following the table, a
   `held_changed` signal, and `return_held()` for closing. Tests for every
   row of the table first.
2. An input action `toggle_inventory` (E). `ui_cancel` closes the bag too.
3. `ui/bag_screen.tscn`: 36 `ItemSlot`s (the same scene), a `bind()` like
   the hotbar's, each slot's `gui_input` → `click_slot()`.
4. The held stack: a `TextureRect` + `Label`, moved to the mouse each frame
   (`get_global_mouse_position()`).
5. Open/close: show/hide, the mouse mode, `return_held()` on close.

**Check:** move a stack from the bag into slot 0: the HUD hotbar shows it
(look under the bag's dark background, or close it). Split 64 into 32 + 32,
merge them back. Swap two stacks. Close with a held stack: it's back in a
slot. No click on the bag ever breaks a block or recaptures the mouse.

<details><summary>Stuck?</summary>

Clicks seem to go nowhere? Something above the slot is eating them: the
held-stack `TextureRect` sitting right under the mouse, or a full-rect
`Control` added after the panel. Check every `mouse_filter` between the
mouse and the slot.
</details>

**Think:** your table has a rule for "same item, slot full". What does it
do? Is that what you'd want as a player?

---

## 9.6 Saving the inventory

**Why.** Part 8's rule: save what the player did. A bag the player sorted is
exactly that.

**How it works.** In `world.json`, readable:

```json
"inventory": {
	"selected_slot": 2,
	"slots": [["stone", 32], null, ["dirt", 7], null, ...]
}
```

- **Item ids, never resource paths, never indexes.** Same reason as the
  block palette: files move, lists get reordered, ids stay. An id that no
  longer exists: `push_warning()` and an empty slot.
- **Don't trust the file.** A count above `max_stack` (you lowered it) or
  below 1 (someone edited the file): clamp it, or split it, but never load a
  broken stack. The model's rules hold *after* loading too.
- **Old saves** have no `"inventory"` key. With `.get("inventory", {})`
  they load with an empty bag. This is the kind of change 8.6's
  `format_version` was for: today the default is enough; the day a field
  changes meaning, it won't be.
- **Autosave** only saves "if something changed" (`_saved_edit_revision`,
  the player's position). Rearranging the bag must count as a change too.

**Your turn**

1. `WorldSave.State` gets the inventory data: a plain shape (ids and counts),
   not `Inventory` itself. `WorldSave` knows formats; it doesn't need to
   know the rules.
2. `Inventory`: functions to export and import that plain shape. Import
   applies the rules (unknown id, bad count).
3. `Main`: save it, restore it on load, and `starting_items` only for a new
   world.
4. A change counter on `Inventory` (bumped in `_set_slot()`), used by the
   autosave check.

**Check:** fill and sort the bag, select slot 6, quicksave, quit. Restart:
same bag, slot 6. In `world.json`, change a count to 999 and an id to
`"unobtainium"`: it loads, with two warnings, and no stack above 64.

**Think:** Part 10 adds a pickaxe that wears out. Where does its durability
go: on the definition, or on the stack? What does that mean for "merge"?

---

## Make it feel good

- **Show what you got.** When `add()` puts an item in a hotbar slot, pop
  that slot (a `Tween` on `scale`, 1.2 → 1.0 in 0.15 s; set the
  `pivot_offset` to the center first). The player sees *where* it went.
- **Name the selection.** On a selection change, show the item's
  `display_name` above the hotbar, and fade it out after a second. New
  players don't know what the icons are.

## Stretch goals

- **Items on the ground.** A broken block with a full bag drops a small
  spinning cube that you pick up by walking over it (`Area3D`). Save them,
  or decide they vanish on unload.
- **Shift-click** moves a stack between the hotbar and the bag in one click.
  It's one more row in your table, and one more test.
- **3D block icons.** Render each block as a small isometric cube in a
  `SubViewport` once at startup and keep the images, or bake them to PNGs
  with a `@tool` script.
- **Tooltips.** `Control.tooltip_text` on a slot: name and count.

## Done when…

- [ ] Items are `.tres` files with a stable `id`, an icon, a stack size and
      a block
- [ ] `Inventory` with 36 slots, tested: add, leftover, remove, signals,
      every row of the click table
- [ ] Breaking gives an item, placing costs one, 1–9 and the wheel select
- [ ] The hotbar and the bag show the same model, and only the model
      changes it
- [ ] Nothing is ever lost: closing the bag returns the held stack
- [ ] The inventory and the selection are saved by id, and a broken save
      loads safely
- [ ] Everything committed

**Next:** Part 10, Gathering and tools. When you're done (or stuck), write
`next part`, `hint for 9.x` or `review 9.x` in the Ziva chat.
