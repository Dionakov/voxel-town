# World generation ideas: pick what to keep

Everything here was built on one branch while Roch was away. Nothing is on master.

What each biome offers and lacks, now and maybe later: [design/biomes.md](design/biomes.md).

**Short on time?** Answer these three questions and skip the rest:

1. *Do you want a world this varied?* If yes, keep everything marked "Yes".
2. *How magical may it be?* The fairy tale side is glowing crystals, sky islands, giant mushrooms, fallen stars, rock spires and pink trees. Each can go on its own.
3. *Who lived here before?* Ruins, lost villages, old roads, mines, temples, red gates, stilt huts, forges, watchtowers and shipwrecks suggest an older people. If the player should be the first, drop those together.

**To drop an idea**, then run `make snapshots`:

- A biome: delete its file in `world/generation/biomes/data/`. Plains, hills, mountains or desert take its place.
- A landmark: delete its file in `world/generation/landmarks/data/`. If a landmark lives only in a biome you drop, delete it too.
- A cave chamber theme: remove its line from `THEMES` in `cave_placer.gd`.
- Mixed borders: set the two `JITTER` numbers in `terrain_shape.gd` to 0.
- Wild wheat, flower fields: delete their files in `world/generation/features/forage/data/`.
- Great caverns: set `CAVERN_CHANCE` in `cave_placer.gd` to 0.
- Clay: set `CLAY_NOISE_THRESHOLD` in `terrain_generator.gd` to 1.
- Patches of bare ground: remove `patch_block` from the biomes in `world/generation/biomes/data/`.
- Place names: delete the `PlaceName` node in `main.tscn`.
- Cactus and dead bushes, cave-only gems, the glow of magma: `git revert` their commit.
- The rest (climate, rivers, lakes, caves, roads): tell Claude, because later ideas were built on top.

I tried this for almost every biome and landmark, one at a time, and for the reverts: the game still generates and its tests pass.
If a revert stops on `terrain_generator_snapshot.json`, keep either version: `make snapshots` writes it again.
"Needs" lists ideas that must stay for this one to work.

**Speed.** Generating one 16×16 column of the world (9 chunks), then building its meshes, took
**8.8 + 3.7 ms** before this branch. It now takes **6.2 + 5.2 ms**. The cost given for an idea is what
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
| 4 | Place names on screen | Yes | none | 43 | `025829f` |
| 5 | Snow, petals and fireflies in the air | Yes | graphics card only | 13, 18, 20, 16 | `b2ff3ed` |
| 6 | Faster chunks and meshes | Yes | -3 ms |  | `e5a7410`, `1c98740`, `a26637c` |
| 7 | Fewer triangles in trees | Yes | -24% triangles |  | `74a4054` |
| 8 | Forest | Yes | +1.1 ms, all trees | 2 | `df1dbc8`, `b53937e` |
| 9 | Birch meadow | Yes | none | 8 | `3809e3a` |
| 10 | Pine forest | Yes | none | 8 | `f10713a` |
| 11 | Autumn forest | Yes | none | 8 | `92b0a88` |
| 12 | Savanna | Yes | none | 8 | `12aaac2` |
| 13 | Snowfield and snowy forest | Yes | none | 8 | `e059dbf` |
| 14 | Ice peaks | Yes | none | 2, 30 | `49c2893` |
| 15 | Frozen lake | Yes | none | 13, 30 | `f73596c` |
| 16 | Marsh | Yes | none | 10, 30 | `6e4488c` |
| 17 | Red canyon and mesa | Yes | none | 2 | `ef6b9af` |
| 18 | Blossom grove | Yes | none | 8 | `5e2fba9` |
| 19 | Jungle | Yes | none | 8 | `7411e97`, `2c88589` |
| 20 | Volcanic land and volcanoes | Yes | none | 2, 43 | `237a738`, `dfad798` |
| 21 | Magma glows at night | Yes | none | 20 | `9980603` |
| 22 | High plateau | Yes | none | 2, 10, 28 | `2bb90a7` |
| 23 | Fields of flowers | Yes | none | 34 | `28b5233` |
| 24 | Reeds along the water | Yes | none | 30, 16 | `8907a10` |
| 25 | Patches of bare ground | Yes | about 0.2 ms | 8, 10, 12, 13, 17, 16, 19 | `0f351f6` |
| 26 | Ravines | Yes | about 0.1 ms |  | `d5563b7` |
| 27 | Willows in the marsh | Yes | none | 16, 19 | `a65459e` |
| 28 | Boulders and fallen trees | Yes | none | 8, 9, 10, 12, 13, 17 | `5d6a885` |
| 29 | Desert dunes | Yes | none |  | `ea004a9` |
| 30 | Rivers and swimming | Yes | under 0.1 ms | 2 | `e607958`, `b1c8323` |
| 31 | Cactus and dead bushes in the desert | Yes | none | 17 | `5a33ebb` |
| 32 | Large lakes | Yes | about 0.1 ms | 2 | `57210e3` |
| 33 | Apple trees | Yes | none | 8 | `1265e9d` |
| 34 | Wild wheat | Yes | under 0.1 ms |  | `b5ba605` |
| 35 | Clay under water | Yes | none | 30 | `5f43cdd` |
| 36 | Caves that lead somewhere | Yes | +1.5 ms | 30 | `d010c95` |
| 37 | Gold and crystals only in caves | Yes | none | 36 | `9042ca9` |
| 38 | Great caverns | Yes | none | 36, 41, 42 | `3e367de` |
| 39 | Richer ore deeper down | Yes | none | 36 | `1146492` |
| 40 | Darker stone deep underground | Yes | none, a little faster |  | `c52ccd3` |
| 41 | Chamber themes | Yes | +0.1 ms | 36 | `42e4a08` |
| 42 | Glowing chambers | Yes | none | 41, 21, 52 | `542ce3f` |
| 43 | Landmark system | Yes | about +1 ms, all landmarks | 30 | `8b0e1cf` |
| 44 | Ruined houses and stone circles | Yes | none | 43 | `838e64f` |
| 45 | Giant oaks | Yes | none | 43 | `48af63e` |
| 46 | Rock arches | Yes | none | 17, 43 | `c3a6790` |
| 47 | Oases | Yes | none | 16, 30, 43 | `29a7301` |
| 48 | Ice spikes | Maybe | none | 30, 43 | `7000ca3` |
| 49 | Broken bridges | Yes | none | 30, 43, 44 | `9f5a445` |
| 50 | Lost villages | Yes | none | 43, 44 | `5cbfbe6` |
| 51 | Overgrown farms | Yes | none | 43, 34 | `b3512ec` |
| 52 | Sky islands | Maybe | none | 43, 21 | `112cfce` |
| 53 | Jungle temples and desert pyramids | Yes | none | 43, 52, 44, 19 | `2c88589` |
| 54 | Old roads | Yes | +0.3 ms | 43, 44 | `2466be0` |
| 55 | Sinkholes | Yes | none | 43, 30 | `10b3315` |
| 56 | Watchtowers | Yes | none | 43, 44 | `50675d3` |
| 57 | Shipwrecks | Yes | none | 43, 30, 32, 44 | `49e0b8f` |
| 58 | Rock spires | Yes | none | 43, 17 | `ea47b2a` |
| 59 | Igloo camps | Maybe | none | 43, 13 | `e6b7a82` |
| 60 | Mountain streams | Yes | none | 43, 30 | `65e07fe` |
| 61 | Abandoned mines | Yes | none | 43 | `3ecd5d5` |
| 62 | Hot springs | Yes | none | 43, 13 | `635bb25` |
| 63 | Giant mushrooms | Yes | none | 43 | `e54e20e` |
| 64 | Fallen stars | Yes | none | 43, 20, 61 | `12781e3` |
| 65 | Paths of red gates | Yes | none | 43, 18, 44 | `a57fd68` |
| 66 | Stilt huts | Yes | none | 43, 16, 19 | `31ed490` |
| 67 | Termite mounds | Yes | none | 43, 12 | `481f6d2` |
| 68 | Old forges | Yes | none | 43, 20, 44 | `87f9dbe` |
| 69 | Coral reefs | Maybe | none | 43, 32 | `13e978a` |
| 70 | Sunken temples | Yes | none | 43, 32, 44, 57 | `930473d` |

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

### 5. Snow, petals and fireflies in the air

Snow falls in cold biomes, petals under pink trees, leaves in autumn, embers over magma, dust in the desert, and fireflies come out at night. A roof keeps it out.

**Opinion:** keep if the frame rate holds on your Mac. I could not measure that here. To drop it, delete the `BiomeAir` node in `main.tscn`.

![Snow, petals and fireflies in the air](images/world_ideas/air.jpg)

### 6. Faster chunks and meshes

Skips buried blocks when building meshes, and fills chunks with less work. The worlds and meshes it makes are identical, block for block.

**Opinion:** keep. It pays for everything else on this page.

### 7. Fewer triangles in trees

Two leaf blocks side by side drew the wall between them twice. Now they draw it once. I compared pictures and see no difference.

**Opinion:** keep, trees are most of the triangles now.

### 8. Forest

Lowlands of oaks and birches with mushrooms. Trees now come in species, so birch logs are a new wood. Birch leaves are edited.

**Opinion:** keep. The other biomes use its tree species and its edited tiles.

![Forest](images/world_ideas/forest.jpg)

### 9. Birch meadow

Open cool plains with birches and four colors of flowers. The flowers are edited from Kenney's grass, and could become dyes or decoration.

**Opinion:** keep. The prettiest place to settle.

![Birch meadow](images/world_ideas/birch.jpg)

### 10. Pine forest

Dense dark pines on mossy hills. The most wood per step, on ground that is hard to build on. Leaves and moss are edited.

**Opinion:** keep.

![Pine forest](images/world_ideas/pine.jpg)

### 11. Autumn forest

Warm hills with orange trees, using a Kenney tile as is.

**Opinion:** keep, though it plays like the forest.

![Autumn forest](images/world_ideas/autumn.jpg)

### 12. Savanna

Hot flat land with dry grass and wide acacias. Great building ground, little wood. Grass and leaves are edited.

**Opinion:** keep.

![Savanna](images/world_ideas/savanna.jpg)

### 13. Snowfield and snowy forest

Frozen plains with almost no trees, and frozen hills full of snowy pines. The pine leaves are edited.

**Opinion:** keep both.

![Snowfield and snowy forest](images/world_ideas/snowyforest.jpg)

### 14. Ice peaks

Mountains of snow over solid ice.

**Opinion:** keep, but it only adds a look for now.

![Ice peaks](images/world_ideas/icepeaks.jpg)

### 15. Frozen lake

Wide sheets of ice with small islands. Flat to cross, with little to live on.

**Opinion:** keep.

![Frozen lake](images/world_ideas/frozenlake.jpg)

### 16. Marsh

A maze of shallow ponds, mud, reeds and mushrooms. Awkward to build in, so bridges and filled ground matter. Mud and reeds are edited.

**Opinion:** keep.

![Marsh](images/world_ideas/marsh.jpg)

### 17. Red canyon and mesa

Terraced cliffs with level bands of colored rock, in hot hills and mountains. Four new building stones. Most colors are edited.

**Opinion:** keep. The most striking place in the world, and a good reason to travel.

![Red canyon and mesa](images/world_ideas/canyon.jpg)

### 18. Blossom grove

Warm open plains with pink blossom trees and white flowers. The leaves are edited.

**Opinion:** keep. Easy ground to build on and a town would look great there.

![Blossom grove](images/world_ideas/blossom.jpg)

### 19. Jungle

Dense tall trees with hanging leaves, bushes and thick grass, in warm lowlands. It takes over part of what was desert. Lots of wood, almost no free ground.

**Opinion:** keep. The leaves use a Kenney tile as is.

![Jungle](images/world_ideas/jungle.jpg)

### 20. Volcanic land and volcanoes

Warm mountains of dark basalt split by glowing cracks, with some cones up to 30 blocks high and magma in the crater. Magma is a solid block for now: it does not flow, burn or light up. The basalt is edited, the magma is a Kenney tile.

**Opinion:** keep. A natural home for a late game heat or metal industry.

![Volcanic land and volcanoes](images/world_ideas/volcanic.jpg)

### 21. Magma glows at night

Any block can now be marked as glowing: it stays bright at night. It does not light the blocks around it.

**Opinion:** keep. Costs nothing and makes nights worth looking at.

![Magma glows at night](images/world_ideas/glow.jpg)

### 22. High plateau

Flat, flowery land 40 blocks above its surroundings, behind cliffs. It takes the cool mountains.

**Opinion:** keep. A great place for a town that is hard to reach: it calls for stairs, tunnels and lifts.

![High plateau](images/world_ideas/plateau.jpg)

### 23. Fields of flowers

Patches of one color of flower in plains, meadows and hills.

**Opinion:** keep. Later, a source of dyes.

![Fields of flowers](images/world_ideas/flowers.jpg)

### 24. Reeds along the water

Reeds grow on the banks of rivers and lakes, wherever the water does not freeze.

**Opinion:** keep. A possible source of fiber close to every start.

![Reeds along the water](images/world_ideas/reeds.jpg)

### 25. Patches of bare ground

Stone shows through in hills, dirt in savannas and autumn woods, moss in forests, ice in snowfields, pale rock in deserts.

**Opinion:** keep. A small change that makes large areas look less uniform.

![Patches of bare ground](images/world_ideas/patches.jpg)

### 26. Ravines

Dry cracks up to 28 blocks deep that cut through mountains, mesas and volcanic land. You walk around, climb down, or build a bridge.

**Opinion:** keep. With rivers, this is what gives roads and bridges a reason to exist.

![Ravines](images/world_ideas/ravine.jpg)

### 27. Willows in the marsh

Wide trees with hanging strands of leaves, instead of plain oaks.

**Opinion:** keep. The marsh gets its own shape.

![Willows in the marsh](images/world_ideas/willow.jpg)

### 28. Boulders and fallen trees

Rocks lie half sunk on hills, blocks of ice in the snow, red ones in the canyon. In forests, some trees lie on the ground and give logs.

**Opinion:** keep. Easy stone and wood early on, and the ground looks less empty.

![Boulders and fallen trees](images/world_ideas/boulders.jpg)

### 29. Desert dunes

Long curved ridges of sand up to 12 blocks high, with flat ground between them.

**Opinion:** keep. It costs nothing and the desert finally looks like one.

![Desert dunes](images/world_ideas/dunes.jpg)

## Water

### 30. Rivers and swimming

Rivers wind through every biome at one water level. They cut valleys through hills and mountains, which gives roads a natural way through, and they need a bridge to cross on foot. They freeze in the cold. You can swim, dive and climb out. Water does not flow, but it fills a hole dug right beside it.

**Opinion:** keep. This changes the map the most, and the tier 2 water wheel needs a river.

![Rivers and swimming](images/world_ideas/rivers.jpg)

### 31. Cactus and dead bushes in the desert

The desert was bare. Both use Kenney tiles as they are.

**Opinion:** keep.

![Cactus and dead bushes in the desert](images/world_ideas/desert.jpg)

### 32. Large lakes

Lakes 100 to 300 blocks wide at the level of the rivers, often with an island in the middle. They freeze in the cold.

**Opinion:** keep. An island town that needs a long bridge is a goal in itself.

![Large lakes](images/world_ideas/lake.jpg)

## Things to gather

### 33. Apple trees

One tree in four in plains and hills. Breaking the leaves often gives an apple, the first food of tier 1. The apple icon is from Kenney, the leaves tile is edited.

**Opinion:** keep, or change how the apple drops. Nothing can be eaten yet.

![Apple trees](images/world_ideas/gathering.jpg)

### 34. Wild wheat

Patches in plains, birch meadows and blossom groves that give wheat and seeds, so a farm can start. New plants that grow in patches need only one data file. See the picture above.

**Opinion:** keep.

### 35. Clay under water

Darker patches of clay on river beds and lake floors. It gives a reason to go to the water, and could become bricks. The tile is edited.

**Opinion:** keep, once bricks have a use. Hard to spot from above.

![Clay under water](images/world_ideas/clay.jpg)

## Underground

### 36. Caves that lead somewhere

About one cave per 190 blocks. Each opens on the surface, winds down at a slope you can walk, sometimes forks, and always ends in a chamber with a normal or pure node. None opens within 90 blocks of the start.

**Opinion:** keep. They are not dark, because the game has no light sources yet: that needs its own work.

![Caves that lead somewhere](images/world_ideas/caves.jpg)

### 37. Gold and crystals only in caves

Gold ore, red crystal and blue crystal nodes never appear on the surface. Only cave chambers hold them, so caves give something nothing else does. They can be mined, but no recipe uses them yet.

**Opinion:** keep, or change which ores are cave-only.

### 38. Great caverns

Some deep tunnels open into a hall about 50 blocks long, with pillars, a lake, glowing tips and three ore nodes. About one every 450 blocks.

**Opinion:** keep. This is the best find underground, and a place for a mining outpost.

![Great caverns](images/world_ideas/cavern.jpg)

### 39. Richer ore deeper down

Near the surface, 3 out of 10 cave nodes are pure. At the bottom, all of them are.

**Opinion:** keep. It gives a reason to go deep. Surface nodes and the starter ores follow your rules as before.

### 40. Darker stone deep underground

Below y 48 the stone slowly turns darker, so you can tell how deep you are. A third of the chambers are down there.

**Opinion:** keep. Later, some ores could exist only in the dark stone.

![Darker stone deep underground](images/world_ideas/deep_stone.jpg)

### 41. Chamber themes

Each chamber has a look of its own: mushroom garden, pool, ice and others.

**Opinion:** keep.

![Chamber themes](images/world_ideas/chambers.jpg)

![Chamber themes](images/world_ideas/chambers2.jpg)

### 42. Glowing chambers

Two more cave chambers: dark rock set with glowing crystals, and, under volcanic land only, a ring of magma around the node.

**Opinion:** keep. The best looking chambers.

![Glowing chambers](images/world_ideas/glow_chambers.jpg)

## Landmarks

### 43. Landmark system

Places one large feature at most per 144×144 cell, on flat dry ground, away from ore nodes and from the start. A new landmark is one script and one data file.

**Opinion:** keep. Every landmark below needs it, and it is the natural way to add more.

### 44. Ruined houses and stone circles

Crumbling brick walls around a plank floor, and rings of standing stones. They bring planks, stone bricks and mossy bricks, which players can also build with. The mossy brick is edited.

**Opinion:** keep. You decide whether earlier people fit the story of the game.

![Ruined houses and stone circles](images/world_ideas/landmarks_buildings.jpg)

### 45. Giant oaks

Rare huge trees in the forests, visible from far away.

**Opinion:** keep. Good for finding your way.

![Giant oaks](images/world_ideas/landmarks_trees.jpg)

### 46. Rock arches

Natural stone arches in the mountains, and red ones in the canyon.

**Opinion:** keep.

![Rock arches](images/world_ideas/landmarks_arches.jpg)

### 47. Oases

A pond, grass and palms in the middle of the desert. The picture also shows ice spikes.

**Opinion:** keep. It makes a desert town possible.

![Oases](images/world_ideas/landmarks_oasis.jpg)

### 48. Ice spikes

Clusters of tall ice spikes in frozen flat land.

**Opinion:** pretty, but the weakest of the landmarks.

### 49. Broken bridges

Old stone bridges over rivers with the middle fallen in. Three to five blocks fix one.

**Opinion:** keep. One of my favorites: it makes the player want a road there.

![Broken bridges](images/world_ideas/bridge.jpg)

### 50. Lost villages

Four ruined houses around a well, joined by worn gravel paths. The picture also shows an overgrown farm.

**Opinion:** keep. A natural place for a second town.

![Lost villages](images/world_ideas/village.jpg)

### 51. Overgrown farms

A fenced field of wild wheat with a water channel.

**Opinion:** keep. It shows the player what a farm looks like before they build one.

### 52. Sky islands

Rare pieces of ground 30 blocks up, with a tree and a new glowing crystal underneath. Nothing leads up there, so the player has to build the way. The crystal tile is edited.

**Opinion:** fun and easy to spot, but it is the only thing in the world that ignores gravity. Drop it if you want a down-to-earth world.

![Sky islands](images/world_ideas/sky_island.jpg)

### 53. Jungle temples and desert pyramids

Stepped pyramids with a doorway on each side and a room lit by glowing crystals.

**Opinion:** keep. The room is the right place for a secret later, such as an alternate recipe.

![Jungle temples and desert pyramids](images/world_ideas/temple.jpg)

![Jungle temples and desert pyramids](images/world_ideas/pyramid.jpg)

### 54. Old roads

Worn gravel roads that wind between villages, ruins, farms, bridges, temples and pyramids less than 280 blocks apart. They stop at the water. Finding one leads you to the next place.

**Opinion:** keep. The cheapest way to make exploring feel guided.

![Old roads](images/world_ideas/road.jpg)

### 55. Sinkholes

Round holes 16 to 26 blocks deep with a pool at the bottom, hanging leaves, and a ledge that winds down along the wall.

**Opinion:** keep. Watch out for falling into one at night.

![Sinkholes](images/world_ideas/sinkhole.jpg)

### 56. Watchtowers

Round ruined towers, 13 to 19 blocks high, with a wooden staircase inside and a view from the top. Old roads lead to them.

**Opinion:** keep. Climbing one to choose where to go next is a good early goal.

![Watchtowers](images/world_ideas/tower.jpg)

### 57. Shipwrecks

Wooden ships sunk in lakes, with the mast above the water.

**Opinion:** keep. A reason to swim, and a good spot for a secret.

![Shipwrecks](images/world_ideas/shipwreck.jpg)

### 58. Rock spires

Thin towers of layered rock with a wider cap, in the canyon and the mesa.

**Opinion:** keep.

![Rock spires](images/world_ideas/spires.jpg)

### 59. Igloo camps

Three snow houses around an old fire pit, in the snowy biomes.

**Opinion:** nice, but they look like bumps from far away.

![Igloo camps](images/world_ideas/igloos.jpg)

### 60. Mountain streams

A spring on a steep slope whose water falls from ledge to ledge into a pool. The water stands still, like all water here.

**Opinion:** keep. A natural place for a first water wheel.

![Mountain streams](images/world_ideas/stream.jpg)

### 61. Abandoned mines

A gallery held up by wooden frames goes into a hillside and ends at a rich ore node. Any landmark can now hold ore nodes.

**Opinion:** keep. It rewards the walk with something the town needs, and old roads lead to it.

![Abandoned mines](images/world_ideas/mine.jpg)

### 62. Hot springs

Warm pools with glowing magma below, in a ring of green in the snow.

**Opinion:** keep. A good reason to settle in the cold: a bath house one day.

![Hot springs](images/world_ideas/hot_spring.jpg)

### 63. Giant mushrooms

Groups of mushrooms as tall as trees, in marshes and forests. Two new blocks: mushroom cap and mushroom stem, from unused tiles of the sheet.

**Opinion:** your taste decides. It makes the world more of a fairy tale.

![Giant mushrooms](images/world_ideas/giant_mushrooms.jpg)

### 64. Fallen stars

A crater of burnt rock with embers, glowing crystals and a rich ore node in the middle.

**Opinion:** keep. You see it glow at night from far away.

![Fallen stars](images/world_ideas/fallen_star.jpg)

### 65. Paths of red gates

A paved path under a row of red gates, up to a glowing stone. In the pink groves, birch meadows and on the plateau.

**Opinion:** keep. One of the prettiest finds.

![Paths of red gates](images/world_ideas/gates.jpg)

### 66. Stilt huts

Two wooden huts above the ground, joined by a boardwalk.

**Opinion:** keep. A ready shelter, and an example of what the player can build.

![Stilt huts](images/world_ideas/stilt_huts.jpg)

### 67. Termite mounds

Pointed towers of hard earth in the savanna.

**Opinion:** fine to drop. A small detail.

![Termite mounds](images/world_ideas/termites.jpg)

### 68. Old forges

A roofless workshop whose furnace still burns, under a tall chimney you see from far away.

**Opinion:** keep. It hints at the industry to come.

![Old forges](images/world_ideas/forge.jpg)

### 69. Coral reefs

Colorful shapes on the bed of warm lakes and rivers. Three new blocks: red, blue and orange coral, from unused tiles.

**Opinion:** pretty when you swim, but water tints the colors a lot. Fine to drop.

![Coral reefs](images/world_ideas/coral.jpg)

### 70. Sunken temples

Rows of pillars on a stone floor under a lake, some of them still above the water.

**Opinion:** keep. It gives large lakes something to look at from the shore.

![Sunken temples](images/world_ideas/sunken_temple.jpg)
