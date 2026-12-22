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
**8.8 + 3.7 ms** before this branch. It now takes **6.0 + 5.1 ms**. The cost given for an idea is what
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
| 4 | Place names on screen | Yes | none | 41 | `025829f` |
| 5 | Faster chunks and meshes | Yes | -3 ms |  | `e5a7410`, `1c98740`, `a26637c` |
| 6 | Fewer triangles in trees | Yes | -24% triangles |  | `74a4054` |
| 7 | Forest | Yes | +1.1 ms, all trees | 2 | `df1dbc8`, `b53937e` |
| 8 | Birch meadow | Yes | none | 7 | `3809e3a` |
| 9 | Pine forest | Yes | none | 7 | `f10713a` |
| 10 | Autumn forest | Yes | none | 7 | `92b0a88` |
| 11 | Savanna | Yes | none | 7 | `12aaac2` |
| 12 | Snowfield and snowy forest | Yes | none | 7 | `e059dbf` |
| 13 | Ice peaks | Yes | none | 2, 28 | `49c2893` |
| 14 | Frozen lake | Yes | none | 12, 28 | `f73596c` |
| 15 | Marsh | Yes | none | 9, 28 | `6e4488c` |
| 16 | Red canyon and mesa | Yes | none | 2 | `ef6b9af` |
| 17 | Blossom grove | Yes | none | 7 | `5e2fba9` |
| 18 | Jungle | Yes | none | 7 | `7411e97`, `2c88589` |
| 19 | Volcanic land and volcanoes | Yes | none | 2, 41 | `237a738`, `dfad798` |
| 20 | Magma glows at night | Yes | none | 19 | `9980603` |
| 21 | High plateau | Yes | none |  | `2bb90a7` |
| 22 | Fields of flowers | Yes | none | 32 | `28b5233` |
| 23 | Reeds along the water | Yes | none | 28, 15 | `8907a10` |
| 24 | Patches of bare ground | Yes | about 0.2 ms | 7, 9, 11, 12, 16, 15, 18 | `0f351f6` |
| 25 | Ravines | Yes | about 0.1 ms |  | `d5563b7` |
| 26 | Boulders and fallen trees | Yes | none | 7, 8, 9, 11, 12, 16 | `5d6a885` |
| 27 | Desert dunes | Yes | none |  | `ea004a9` |
| 28 | Rivers and swimming | Yes | under 0.1 ms | 2 | `e607958`, `b1c8323` |
| 29 | Cactus and dead bushes in the desert | Yes | none | 16 | `5a33ebb` |
| 30 | Large lakes | Yes | about 0.1 ms | 2 | `57210e3` |
| 31 | Apple trees | Yes | none | 7 | `1265e9d` |
| 32 | Wild wheat | Yes | under 0.1 ms |  | `b5ba605` |
| 33 | Clay under water | Yes | none | 28 | `5f43cdd` |
| 34 | Caves that lead somewhere | Yes | +1.5 ms | 28 | `d010c95` |
| 35 | Gold and crystals only in caves | Yes | none | 34 | `9042ca9` |
| 36 | Great caverns | Yes | none | 34, 39, 40 | `3e367de` |
| 37 | Richer ore deeper down | Yes | none | 34 | `1146492` |
| 38 | Darker stone deep underground | Yes | none, a little faster |  | `c52ccd3` |
| 39 | Chamber themes | Yes | +0.1 ms | 34 | `42e4a08` |
| 40 | Glowing chambers | Yes | none | 39, 20, 50 | `542ce3f` |
| 41 | Landmark system | Yes | about +1 ms, all landmarks | 28 | `8b0e1cf` |
| 42 | Ruined houses and stone circles | Yes | none | 41 | `838e64f` |
| 43 | Giant oaks | Yes | none | 41 | `48af63e` |
| 44 | Rock arches | Yes | none | 16, 41 | `c3a6790` |
| 45 | Oases | Yes | none | 15, 28, 41 | `29a7301` |
| 46 | Ice spikes | Maybe | none | 28, 41 | `7000ca3` |
| 47 | Broken bridges | Yes | none | 28, 41, 42 | `9f5a445` |
| 48 | Lost villages | Yes | none | 41, 42 | `5cbfbe6` |
| 49 | Overgrown farms | Yes | none | 41, 32 | `b3512ec` |
| 50 | Sky islands | Maybe | none | 41, 20 | `112cfce` |
| 51 | Jungle temples and desert pyramids | Yes | none | 41, 50, 42, 18 | `2c88589` |
| 52 | Old roads | Yes | +0.3 ms | 41, 42 | `2466be0` |
| 53 | Sinkholes | Yes | none | 41, 28 | `10b3315` |
| 54 | Watchtowers | Yes | none | 41, 42 | `50675d3` |
| 55 | Shipwrecks | Yes | none | 41, 28, 30, 42 | `49e0b8f` |
| 56 | Rock spires | Yes | none | 41, 16 | `ea47b2a` |
| 57 | Igloo camps | Maybe | none | 41, 12 | `e6b7a82` |
| 58 | Mountain streams | Yes | none | 41, 28 | `65e07fe` |
| 59 | Abandoned mines | Yes | none | 41 | `3ecd5d5` |
| 60 | Hot springs | Yes | none | 41, 12 | `635bb25` |
| 61 | Giant mushrooms | Yes | none | 41 | `e54e20e` |
| 62 | Fallen stars | Yes | none | 41, 19, 59 | `12781e3` |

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

### 21. High plateau

Flat, flowery land 40 blocks above its surroundings, behind cliffs. It takes the cool mountains.

**Opinion:** keep. A great place for a town that is hard to reach: it calls for stairs, tunnels and lifts.

![High plateau](images/world_ideas/plateau.jpg)

### 22. Fields of flowers

Patches of one color of flower in plains, meadows and hills.

**Opinion:** keep. Later, a source of dyes.

![Fields of flowers](images/world_ideas/flowers.jpg)

### 23. Reeds along the water

Reeds grow on the banks of rivers and lakes, wherever the water does not freeze.

**Opinion:** keep. A possible source of fiber close to every start.

![Reeds along the water](images/world_ideas/reeds.jpg)

### 24. Patches of bare ground

Stone shows through in hills, dirt in savannas and autumn woods, moss in forests, ice in snowfields, pale rock in deserts.

**Opinion:** keep. A small change that makes large areas look less uniform.

![Patches of bare ground](images/world_ideas/patches.jpg)

### 25. Ravines

Dry cracks up to 28 blocks deep that cut through mountains, mesas and volcanic land. You walk around, climb down, or build a bridge.

**Opinion:** keep. With rivers, this is what gives roads and bridges a reason to exist.

![Ravines](images/world_ideas/ravine.jpg)

### 26. Boulders and fallen trees

Rocks lie half sunk on hills, blocks of ice in the snow, red ones in the canyon. In forests, some trees lie on the ground and give logs.

**Opinion:** keep. Easy stone and wood early on, and the ground looks less empty.

![Boulders and fallen trees](images/world_ideas/boulders.jpg)

### 27. Desert dunes

Long curved ridges of sand up to 12 blocks high, with flat ground between them.

**Opinion:** keep. It costs nothing and the desert finally looks like one.

![Desert dunes](images/world_ideas/dunes.jpg)

## Water

### 28. Rivers and swimming

Rivers wind through every biome at one water level. They cut valleys through hills and mountains, which gives roads a natural way through, and they need a bridge to cross on foot. They freeze in the cold. You can swim, dive and climb out. Water does not flow, but it fills a hole dug right beside it.

**Opinion:** keep. This changes the map the most, and the tier 2 water wheel needs a river.

![Rivers and swimming](images/world_ideas/rivers.jpg)

### 29. Cactus and dead bushes in the desert

The desert was bare. Both use Kenney tiles as they are.

**Opinion:** keep.

![Cactus and dead bushes in the desert](images/world_ideas/desert.jpg)

### 30. Large lakes

Lakes 100 to 300 blocks wide at the level of the rivers, often with an island in the middle. They freeze in the cold.

**Opinion:** keep. An island town that needs a long bridge is a goal in itself.

![Large lakes](images/world_ideas/lake.jpg)

## Things to gather

### 31. Apple trees

One tree in four in plains and hills. Breaking the leaves often gives an apple, the first food of tier 1. The apple icon is from Kenney, the leaves tile is edited.

**Opinion:** keep, or change how the apple drops. Nothing can be eaten yet.

![Apple trees](images/world_ideas/gathering.jpg)

### 32. Wild wheat

Patches in plains, birch meadows and blossom groves that give wheat and seeds, so a farm can start. New plants that grow in patches need only one data file. See the picture above.

**Opinion:** keep.

### 33. Clay under water

Darker patches of clay on river beds and lake floors. It gives a reason to go to the water, and could become bricks. The tile is edited.

**Opinion:** keep, once bricks have a use. Hard to spot from above.

![Clay under water](images/world_ideas/clay.jpg)

## Underground

### 34. Caves that lead somewhere

About one cave per 190 blocks. Each opens on the surface, winds down at a slope you can walk, sometimes forks, and always ends in a chamber with a normal or pure node. None opens within 90 blocks of the start.

**Opinion:** keep. They are not dark, because the game has no light sources yet: that needs its own work.

![Caves that lead somewhere](images/world_ideas/caves.jpg)

### 35. Gold and crystals only in caves

Gold ore, red crystal and blue crystal nodes never appear on the surface. Only cave chambers hold them, so caves give something nothing else does. They can be mined, but no recipe uses them yet.

**Opinion:** keep, or change which ores are cave-only.

### 36. Great caverns

Some deep tunnels open into a hall about 50 blocks long, with pillars, a lake, glowing tips and three ore nodes. About one every 450 blocks.

**Opinion:** keep. This is the best find underground, and a place for a mining outpost.

![Great caverns](images/world_ideas/cavern.jpg)

### 37. Richer ore deeper down

Near the surface, 3 out of 10 cave nodes are pure. At the bottom, all of them are.

**Opinion:** keep. It gives a reason to go deep. Surface nodes and the starter ores follow your rules as before.

### 38. Darker stone deep underground

Below y 48 the stone slowly turns darker, so you can tell how deep you are. A third of the chambers are down there.

**Opinion:** keep. Later, some ores could exist only in the dark stone.

![Darker stone deep underground](images/world_ideas/deep_stone.jpg)

### 39. Chamber themes

Each chamber has a look of its own: mushroom garden, pool, ice and others.

**Opinion:** keep.

![Chamber themes](images/world_ideas/chambers.jpg)

![Chamber themes](images/world_ideas/chambers2.jpg)

### 40. Glowing chambers

Two more cave chambers: dark rock set with glowing crystals, and, under volcanic land only, a ring of magma around the node.

**Opinion:** keep. The best looking chambers.

![Glowing chambers](images/world_ideas/glow_chambers.jpg)

## Landmarks

### 41. Landmark system

Places one large feature at most per 144×144 cell, on flat dry ground, away from ore nodes and from the start. A new landmark is one script and one data file.

**Opinion:** keep. Every landmark below needs it, and it is the natural way to add more.

### 42. Ruined houses and stone circles

Crumbling brick walls around a plank floor, and rings of standing stones. They bring planks, stone bricks and mossy bricks, which players can also build with. The mossy brick is edited.

**Opinion:** keep. You decide whether earlier people fit the story of the game.

![Ruined houses and stone circles](images/world_ideas/landmarks_buildings.jpg)

### 43. Giant oaks

Rare huge trees in the forests, visible from far away.

**Opinion:** keep. Good for finding your way.

![Giant oaks](images/world_ideas/landmarks_trees.jpg)

### 44. Rock arches

Natural stone arches in the mountains, and red ones in the canyon.

**Opinion:** keep.

![Rock arches](images/world_ideas/landmarks_arches.jpg)

### 45. Oases

A pond, grass and palms in the middle of the desert. The picture also shows ice spikes.

**Opinion:** keep. It makes a desert town possible.

![Oases](images/world_ideas/landmarks_oasis.jpg)

### 46. Ice spikes

Clusters of tall ice spikes in frozen flat land.

**Opinion:** pretty, but the weakest of the landmarks.

### 47. Broken bridges

Old stone bridges over rivers with the middle fallen in. Three to five blocks fix one.

**Opinion:** keep. One of my favorites: it makes the player want a road there.

![Broken bridges](images/world_ideas/bridge.jpg)

### 48. Lost villages

Four ruined houses around a well, joined by worn gravel paths. The picture also shows an overgrown farm.

**Opinion:** keep. A natural place for a second town.

![Lost villages](images/world_ideas/village.jpg)

### 49. Overgrown farms

A fenced field of wild wheat with a water channel.

**Opinion:** keep. It shows the player what a farm looks like before they build one.

### 50. Sky islands

Rare pieces of ground 30 blocks up, with a tree and a new glowing crystal underneath. Nothing leads up there, so the player has to build the way. The crystal tile is edited.

**Opinion:** fun and easy to spot, but it is the only thing in the world that ignores gravity. Drop it if you want a down-to-earth world.

![Sky islands](images/world_ideas/sky_island.jpg)

### 51. Jungle temples and desert pyramids

Stepped pyramids with a doorway on each side and a room lit by glowing crystals.

**Opinion:** keep. The room is the right place for a secret later, such as an alternate recipe.

![Jungle temples and desert pyramids](images/world_ideas/temple.jpg)

![Jungle temples and desert pyramids](images/world_ideas/pyramid.jpg)

### 52. Old roads

Worn gravel roads that wind between villages, ruins, farms, bridges, temples and pyramids less than 280 blocks apart. They stop at the water. Finding one leads you to the next place.

**Opinion:** keep. The cheapest way to make exploring feel guided.

![Old roads](images/world_ideas/road.jpg)

### 53. Sinkholes

Round holes 16 to 26 blocks deep with a pool at the bottom, hanging leaves, and a ledge that winds down along the wall.

**Opinion:** keep. Watch out for falling into one at night.

![Sinkholes](images/world_ideas/sinkhole.jpg)

### 54. Watchtowers

Round ruined towers, 13 to 19 blocks high, with a wooden staircase inside and a view from the top. Old roads lead to them.

**Opinion:** keep. Climbing one to choose where to go next is a good early goal.

![Watchtowers](images/world_ideas/tower.jpg)

### 55. Shipwrecks

Wooden ships sunk in lakes, with the mast above the water.

**Opinion:** keep. A reason to swim, and a good spot for a secret.

![Shipwrecks](images/world_ideas/shipwreck.jpg)

### 56. Rock spires

Thin towers of layered rock with a wider cap, in the canyon and the mesa.

**Opinion:** keep.

![Rock spires](images/world_ideas/spires.jpg)

### 57. Igloo camps

Three snow houses around an old fire pit, in the snowy biomes.

**Opinion:** nice, but they look like bumps from far away.

![Igloo camps](images/world_ideas/igloos.jpg)

### 58. Mountain streams

A spring on a steep slope whose water falls from ledge to ledge into a pool. The water stands still, like all water here.

**Opinion:** keep. A natural place for a first water wheel.

![Mountain streams](images/world_ideas/stream.jpg)

### 59. Abandoned mines

A gallery held up by wooden frames goes into a hillside and ends at a rich ore node. Any landmark can now hold ore nodes.

**Opinion:** keep. It rewards the walk with something the town needs, and old roads lead to it.

![Abandoned mines](images/world_ideas/mine.jpg)

### 60. Hot springs

Warm pools with glowing magma below, in a ring of green in the snow.

**Opinion:** keep. A good reason to settle in the cold: a bath house one day.

![Hot springs](images/world_ideas/hot_spring.jpg)

### 61. Giant mushrooms

Groups of mushrooms as tall as trees, in marshes and forests. Two new blocks: mushroom cap and mushroom stem, from unused tiles of the sheet.

**Opinion:** your taste decides. It makes the world more of a fairy tale.

![Giant mushrooms](images/world_ideas/giant_mushrooms.jpg)

### 62. Fallen stars

A crater of burnt rock with embers, glowing crystals and a rich ore node in the middle.

**Opinion:** keep. You see it glow at night from far away.

![Fallen stars](images/world_ideas/fallen_star.jpg)
