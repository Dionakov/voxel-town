# World generation ideas: pick what to keep

Everything here was built on one branch while Roch was away. Nothing is on master.

**To drop an idea**, then run `make snapshots`:

- A biome: delete its file in `world/generation/biomes/data/`. Plains, hills, mountains or desert take its place.
- A landmark: delete its file in `world/generation/landmarks/data/`. If a landmark lives only in a biome you drop, delete it too.
- A cave chamber theme: remove its line from `THEMES` in `cave_placer.gd`.
- Mixed borders: set the two `JITTER` numbers in `terrain_shape.gd` to 0.
- Wild wheat: delete its file in `world/generation/features/forage/data/`.
- Clay: set `CLAY_NOISE_THRESHOLD` in `terrain_generator.gd` to 1.
- Patches of bare ground: remove `patch_block` from the biomes in `world/generation/biomes/data/`.
- Place names: delete the `PlaceName` node in `main.tscn`.
- Cactus and dead bushes, cave-only gems, the glow of magma: `git revert` their commit.
- The rest (climate, rivers, lakes, caves, roads): tell Claude, because later ideas were built on top.

I tried this for almost every biome and landmark, one at a time, and for the reverts: the game still generates and its tests pass.
"Needs" lists ideas that must stay for this one to work.

**Speed.** Generating one 16×16 column of the world (9 chunks), then building its meshes, took
**8.8 + 3.7 ms** before this branch. It now takes **6.4 + 5.1 ms**. The cost given for an idea is what
it adds to the generation. Measured on a cloud machine without a graphics card, so frame rate
still has to be checked on a real one.

**Art.** No AI-generated art. New blocks use Kenney's Voxel Pack, already in the repository.
"Edited" means the tile was recolored or lightly edited by `art_src/derive_tiles.py`.

Old test worlds will look different, because the terrain rules changed.

## Summary

| | Idea | Keep? | Cost | Needs | Commits |
|---|---|---|---|---|---|
| 1 | Plan each column once | Yes | 9.2 → 3.0 ms |  | `7631f14` |
| 2 | Biomes by climate, and a better start | Yes | +0.2 ms |  | `dd1eea8`, `1fbe684` |
| 3 | Mixed borders between biomes | Yes | none |  | `2853958` |
| 4 | Place names on screen | Yes | none | 32 | `025829f` |
| 5 | Faster chunks and meshes | Yes | -3 ms |  | `e5a7410`, `1c98740`, `a26637c` |
| 6 | Fewer triangles in trees | Yes | -24% triangles |  | `74a4054` |
| 7 | Forest | Yes | +1.1 ms, all trees | 2 | `df1dbc8`, `b53937e` |
| 8 | Birch meadow | Yes | none | 7 | `3809e3a` |
| 9 | Pine forest | Yes | none | 7 | `f10713a` |
| 10 | Autumn forest | Yes | none | 7 | `92b0a88` |
| 11 | Savanna | Yes | none | 7 | `12aaac2` |
| 12 | Snowfield and snowy forest | Yes | none | 7 | `e059dbf` |
| 13 | Ice peaks | Yes | none | 2, 22 | `49c2893` |
| 14 | Frozen lake | Yes | none | 12, 22 | `f73596c` |
| 15 | Marsh | Yes | none | 9, 22 | `6e4488c` |
| 16 | Red canyon and mesa | Yes | none | 2 | `ef6b9af` |
| 17 | Blossom grove | Yes | none | 7 | `5e2fba9` |
| 18 | Jungle | Yes | none | 7 | `7411e97`, `2c88589` |
| 19 | Volcanic land and volcanoes | Yes | none | 2, 32 | `237a738`, `dfad798` |
| 20 | Magma glows at night | Yes | none | 19 | `9980603` |
| 21 | Patches of bare ground | Yes | about 0.2 ms | 7, 9, 11, 12, 16, 15, 18 | `0f351f6` |
| 22 | Rivers and swimming | Yes | under 0.1 ms | 2 | `e607958`, `b1c8323` |
| 23 | Cactus and dead bushes in the desert | Yes | none | 16 | `5a33ebb` |
| 24 | Large lakes | Yes | about 0.1 ms | 2 | `57210e3` |
| 25 | Apple trees | Yes | none | 7 | `1265e9d` |
| 26 | Wild wheat | Yes | under 0.1 ms |  | `b5ba605` |
| 27 | Clay under water | Yes | none | 22 | `5f43cdd` |
| 28 | Caves that lead somewhere | Yes | +1.5 ms | 22 | `d010c95` |
| 29 | Gold and crystals only in caves | Yes | none | 28 | `9042ca9` |
| 30 | Chamber themes | Yes | +0.1 ms | 28 | `42e4a08` |
| 31 | Glowing chambers | Yes | none | 30, 20, 41 | `542ce3f` |
| 32 | Landmark system | Yes | about +1 ms, all landmarks | 22 | `8b0e1cf` |
| 33 | Ruined houses and stone circles | Yes | none | 32 | `838e64f` |
| 34 | Giant oaks | Yes | none | 32 | `48af63e` |
| 35 | Rock arches | Yes | none | 16, 32 | `c3a6790` |
| 36 | Oases | Yes | none | 15, 22, 32 | `29a7301` |
| 37 | Ice spikes | Maybe | none | 22, 32 | `7000ca3` |
| 38 | Broken bridges | Yes | none | 22, 32, 33 | `9f5a445` |
| 39 | Lost villages | Yes | none | 32, 33 | `5cbfbe6` |
| 40 | Overgrown farms | Yes | none | 32, 26 | `b3512ec` |
| 41 | Sky islands | Maybe | none | 32, 20 | `112cfce` |
| 42 | Jungle temples and desert pyramids | Yes | none | 32, 41, 33, 18 | `2c88589` |
| 43 | Old roads | Yes | +0.3 ms | 32, 33 | `2466be0` |
| 44 | Sinkholes | Yes | none | 32, 22 | `10b3315` |
| 45 | Watchtowers | Yes | none | 32, 33 | `50675d3` |
| 46 | Shipwrecks | Yes | none | 32, 22, 24, 33 | `49e0b8f` |
| 47 | Rock spires | Yes | none | 32, 16 | `ea47b2a` |
| 48 | Igloo camps | Maybe | none | 32, 12 | `e6b7a82` |
| 49 | Mountain streams | Yes | none | 32, 22 | `65e07fe` |

## Groundwork

### 1. Plan each column once

The 9 chunks stacked at one place each worked out the same heights, trees and nodes. Now they share them. The terrain it makes is identical.

**Opinion:** keep it even if you drop everything else.

### 2. Biomes by climate, and a better start

A biome now depends on the landform (mountains, hills, plains, lowlands) and on the climate (frozen to hot). Climate changes slowly, so snow and canyons are a real trip. Every world used to start on the same plains and hills border. Now each starts in open plains, on dry land, with woods and at least two other biomes within about 160 blocks. The starter ore rules are unchanged.

**Opinion:** keep. Every biome below needs it.

### 3. Mixed borders between biomes

The ground of two biomes mixes over a few blocks, instead of changing along a clean line.

**Opinion:** keep, small and cheap.

![Mixed borders between biomes](images/world_ideas/border.jpg)

### 4. Place names on screen

The name of a landmark appears the first time you walk into it, and the name of a biome after two seconds in it. Found landmarks are forgotten when the game closes.

**Opinion:** keep. It turns every find into a small event. Remembering finds in the save would be the next step.

![Place names on screen](images/world_ideas/place_name.jpg)

## Biomes

### 5. Faster chunks and meshes

Skips buried blocks when building meshes, and fills chunks with less work. The worlds and meshes it makes are identical, block for block.

**Opinion:** keep. It pays for everything else on this page.

### 6. Fewer triangles in trees

Two leaf blocks side by side drew the wall between them twice. Now they draw it once. I compared pictures and see no difference.

**Opinion:** keep, trees are most of the triangles now.

### 7. Forest

Lowlands of oaks and birches with mushrooms. Trees now come in species, so birch logs are a new wood. Birch leaves are edited.

**Opinion:** keep. The other biomes use its tree species and its edited tiles.

![Forest](images/world_ideas/forest.jpg)

### 8. Birch meadow

Open cool plains with birches and four colors of flowers. The flowers are edited from Kenney's grass, and could become dyes or decoration.

**Opinion:** keep. The prettiest place to settle.

![Birch meadow](images/world_ideas/birch.jpg)

### 9. Pine forest

Dense dark pines on mossy hills. The most wood per step, on ground that is hard to build on. Leaves and moss are edited.

**Opinion:** keep.

![Pine forest](images/world_ideas/pine.jpg)

### 10. Autumn forest

Warm hills with orange trees, using a Kenney tile as is.

**Opinion:** keep, though it plays like the forest.

![Autumn forest](images/world_ideas/autumn.jpg)

### 11. Savanna

Hot flat land with dry grass and wide acacias. Great building ground, little wood. Grass and leaves are edited.

**Opinion:** keep.

![Savanna](images/world_ideas/savanna.jpg)

### 12. Snowfield and snowy forest

Frozen plains with almost no trees, and frozen hills full of snowy pines. The pine leaves are edited.

**Opinion:** keep both.

![Snowfield and snowy forest](images/world_ideas/snowyforest.jpg)

### 13. Ice peaks

Mountains of snow over solid ice.

**Opinion:** keep, but it only adds a look for now.

![Ice peaks](images/world_ideas/icepeaks.jpg)

### 14. Frozen lake

Wide sheets of ice with small islands. Flat to cross, with little to live on.

**Opinion:** keep.

![Frozen lake](images/world_ideas/frozenlake.jpg)

### 15. Marsh

A maze of shallow ponds, mud, reeds and mushrooms. Awkward to build in, so bridges and filled ground matter. Mud and reeds are edited.

**Opinion:** keep.

![Marsh](images/world_ideas/marsh.jpg)

### 16. Red canyon and mesa

Terraced cliffs with level bands of colored rock, in hot hills and mountains. Four new building stones. Most colors are edited.

**Opinion:** keep. The most striking place in the world, and a good reason to travel.

![Red canyon and mesa](images/world_ideas/canyon.jpg)

### 17. Blossom grove

Warm open plains with pink blossom trees and white flowers. The leaves are edited.

**Opinion:** keep. Easy ground to build on and a town would look great there.

![Blossom grove](images/world_ideas/blossom.jpg)

### 18. Jungle

Dense tall trees with hanging leaves, bushes and thick grass, in warm lowlands. It takes over part of what was desert. Lots of wood, almost no free ground.

**Opinion:** keep. The leaves use a Kenney tile as is.

![Jungle](images/world_ideas/jungle.jpg)

### 19. Volcanic land and volcanoes

Warm mountains of dark basalt split by glowing cracks, with some cones up to 30 blocks high and magma in the crater. Magma is a solid block for now: it does not flow, burn or light up. The basalt is edited, the magma is a Kenney tile.

**Opinion:** keep. A natural home for a late game heat or metal industry.

![Volcanic land and volcanoes](images/world_ideas/volcanic.jpg)

### 20. Magma glows at night

Any block can now be marked as glowing: it stays bright at night. It does not light the blocks around it.

**Opinion:** keep. Costs nothing and makes nights worth looking at.

![Magma glows at night](images/world_ideas/glow.jpg)

### 21. Patches of bare ground

Stone shows through in hills, dirt in savannas and autumn woods, moss in forests, ice in snowfields, pale rock in deserts.

**Opinion:** keep. A small change that makes large areas look less uniform.

![Patches of bare ground](images/world_ideas/patches.jpg)

## Water

### 22. Rivers and swimming

Rivers wind through every biome at one water level. They cut valleys through hills and mountains, which gives roads a natural way through, and they need a bridge to cross on foot. They freeze in the cold. You can swim, dive and climb out. Water does not flow, but it fills a hole dug right beside it.

**Opinion:** keep. This changes the map the most, and the tier 2 water wheel needs a river.

![Rivers and swimming](images/world_ideas/rivers.jpg)

### 23. Cactus and dead bushes in the desert

The desert was bare. Both use Kenney tiles as they are.

**Opinion:** keep.

![Cactus and dead bushes in the desert](images/world_ideas/desert.jpg)

### 24. Large lakes

Lakes 100 to 300 blocks wide at the level of the rivers, often with an island in the middle. They freeze in the cold.

**Opinion:** keep. An island town that needs a long bridge is a goal in itself.

![Large lakes](images/world_ideas/lake.jpg)

## Things to gather

### 25. Apple trees

One tree in four in plains and hills. Breaking the leaves often gives an apple, the first food of tier 1. The apple icon is from Kenney, the leaves tile is edited.

**Opinion:** keep, or change how the apple drops. Nothing can be eaten yet.

![Apple trees](images/world_ideas/gathering.jpg)

### 26. Wild wheat

Patches in plains, birch meadows and blossom groves that give wheat and seeds, so a farm can start. New plants that grow in patches need only one data file. See the picture above.

**Opinion:** keep.

### 27. Clay under water

Darker patches of clay on river beds and lake floors. It gives a reason to go to the water, and could become bricks. The tile is edited.

**Opinion:** keep, once bricks have a use. Hard to spot from above.

![Clay under water](images/world_ideas/clay.jpg)

## Underground

### 28. Caves that lead somewhere

About one cave per 190 blocks. Each opens on the surface, winds down at a slope you can walk, sometimes forks, and always ends in a chamber with a normal or pure node. None opens within 90 blocks of the start.

**Opinion:** keep. They are not dark, because the game has no light sources yet: that needs its own work.

![Caves that lead somewhere](images/world_ideas/caves.jpg)

### 29. Gold and crystals only in caves

Gold ore, red crystal and blue crystal nodes never appear on the surface. Only cave chambers hold them, so caves give something nothing else does. They can be mined, but no recipe uses them yet.

**Opinion:** keep, or change which ores are cave-only.

### 30. Chamber themes

Each chamber has a look of its own: mushroom garden, pool, ice and others.

**Opinion:** keep.

![Chamber themes](images/world_ideas/chambers.jpg)

![Chamber themes](images/world_ideas/chambers2.jpg)

### 31. Glowing chambers

Two more cave chambers: dark rock set with glowing crystals, and, under volcanic land only, a ring of magma around the node.

**Opinion:** keep. The best looking chambers.

![Glowing chambers](images/world_ideas/glow_chambers.jpg)

## Landmarks

### 32. Landmark system

Places one large feature at most per 144×144 cell, on flat dry ground, away from ore nodes and from the start. A new landmark is one script and one data file.

**Opinion:** keep. Every landmark below needs it, and it is the natural way to add more.

### 33. Ruined houses and stone circles

Crumbling brick walls around a plank floor, and rings of standing stones. They bring planks, stone bricks and mossy bricks, which players can also build with. The mossy brick is edited.

**Opinion:** keep. You decide whether earlier people fit the story of the game.

![Ruined houses and stone circles](images/world_ideas/landmarks_buildings.jpg)

### 34. Giant oaks

Rare huge trees in the forests, visible from far away.

**Opinion:** keep. Good for finding your way.

![Giant oaks](images/world_ideas/landmarks_trees.jpg)

### 35. Rock arches

Natural stone arches in the mountains, and red ones in the canyon.

**Opinion:** keep.

![Rock arches](images/world_ideas/landmarks_arches.jpg)

### 36. Oases

A pond, grass and palms in the middle of the desert. The picture also shows ice spikes.

**Opinion:** keep. It makes a desert town possible.

![Oases](images/world_ideas/landmarks_oasis.jpg)

### 37. Ice spikes

Clusters of tall ice spikes in frozen flat land.

**Opinion:** pretty, but the weakest of the landmarks.

### 38. Broken bridges

Old stone bridges over rivers with the middle fallen in. Three to five blocks fix one.

**Opinion:** keep. One of my favorites: it makes the player want a road there.

![Broken bridges](images/world_ideas/bridge.jpg)

### 39. Lost villages

Four ruined houses around a well, joined by worn gravel paths. The picture also shows an overgrown farm.

**Opinion:** keep. A natural place for a second town.

![Lost villages](images/world_ideas/village.jpg)

### 40. Overgrown farms

A fenced field of wild wheat with a water channel.

**Opinion:** keep. It shows the player what a farm looks like before they build one.

### 41. Sky islands

Rare pieces of ground 30 blocks up, with a tree and a new glowing crystal underneath. Nothing leads up there, so the player has to build the way. The crystal tile is edited.

**Opinion:** fun and easy to spot, but it is the only thing in the world that ignores gravity. Drop it if you want a down-to-earth world.

![Sky islands](images/world_ideas/sky_island.jpg)

### 42. Jungle temples and desert pyramids

Stepped pyramids with a doorway on each side and a room lit by glowing crystals.

**Opinion:** keep. The room is the right place for a secret later, such as an alternate recipe.

![Jungle temples and desert pyramids](images/world_ideas/temple.jpg)

![Jungle temples and desert pyramids](images/world_ideas/pyramid.jpg)

### 43. Old roads

Worn gravel roads that wind between villages, ruins, farms, bridges, temples and pyramids less than 280 blocks apart. They stop at the water. Finding one leads you to the next place.

**Opinion:** keep. The cheapest way to make exploring feel guided.

![Old roads](images/world_ideas/road.jpg)

### 44. Sinkholes

Round holes 16 to 26 blocks deep with a pool at the bottom, hanging leaves, and a ledge that winds down along the wall.

**Opinion:** keep. Watch out for falling into one at night.

![Sinkholes](images/world_ideas/sinkhole.jpg)

### 45. Watchtowers

Round ruined towers, 13 to 19 blocks high, with a wooden staircase inside and a view from the top. Old roads lead to them.

**Opinion:** keep. Climbing one to choose where to go next is a good early goal.

![Watchtowers](images/world_ideas/tower.jpg)

### 46. Shipwrecks

Wooden ships sunk in lakes, with the mast above the water.

**Opinion:** keep. A reason to swim, and a good spot for a secret.

![Shipwrecks](images/world_ideas/shipwreck.jpg)

### 47. Rock spires

Thin towers of layered rock with a wider cap, in the canyon and the mesa.

**Opinion:** keep.

![Rock spires](images/world_ideas/spires.jpg)

### 48. Igloo camps

Three snow houses around an old fire pit, in the snowy biomes.

**Opinion:** nice, but they look like bumps from far away.

![Igloo camps](images/world_ideas/igloos.jpg)

### 49. Mountain streams

A spring on a steep slope whose water falls from ledge to ledge into a pool. The water stands still, like all water here.

**Opinion:** keep. A natural place for a first water wheel.

![Mountain streams](images/world_ideas/stream.jpg)
