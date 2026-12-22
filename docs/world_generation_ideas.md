# World generation ideas: pick what to keep

Everything here was built on one branch while Roch was away. Nothing is on master.

**To drop an idea**, then run `make snapshots`:

- A biome: delete its file in `world/generation/biomes/data/`. Plains, hills, mountains or desert take its place.
- A landmark: delete its file in `world/generation/landmarks/data/`. If a landmark lives only in a biome you drop, delete it too.
- A cave chamber theme: remove its line from `THEMES` in `cave_placer.gd`.
- Mixed borders: set the two `JITTER` numbers in `terrain_shape.gd` to 0.
- Cactus and dead bushes, cave-only gems: `git revert` their commit.
- The rest (climate, rivers, caves): tell Claude, because later ideas were built on top.

I tried this for each biome, the landmarks and the two reverts: the game still generates and its tests pass.
"Needs" lists ideas that must stay for this one to work.

**Speed.** Generating one 16×16 column of the world (9 chunks), then building its meshes, took
**8.9 + 3.8 ms** before this branch. It now takes **6.3 + 6.9 ms**. The cost given for an idea is what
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
| 4 | Fewer triangles in trees | Yes | -24% triangles |  | `74a4054` |
| 5 | Forest | Yes | +1.1 ms, all trees | 2 | `df1dbc8`, `b53937e` |
| 6 | Birch meadow | Yes | none | 5 | `3809e3a` |
| 7 | Pine forest | Yes | none | 5 | `f10713a` |
| 8 | Autumn forest | Yes | none | 5 | `92b0a88` |
| 9 | Savanna | Yes | none | 5 | `12aaac2` |
| 10 | Snowfield and snowy forest | Yes | none | 5 | `e059dbf` |
| 11 | Ice peaks | Yes | none | 2, 18 | `49c2893` |
| 12 | Frozen lake | Yes | none | 10, 18 | `f73596c` |
| 13 | Marsh | Yes | none | 7, 18 | `6e4488c` |
| 14 | Red canyon and mesa | Yes | none | 2 | `ef6b9af` |
| 15 | Blossom grove | Yes | none | 5 | `5e2fba9` |
| 16 | Jungle | Yes | none | 5 | `7411e97` |
| 17 | Volcanic land and volcanoes | Yes | none | 2, 26 | `237a738`, `dfad798` |
| 18 | Rivers and swimming | Yes | under 0.1 ms | 2 | `e607958`, `b1c8323` |
| 19 | Cactus and dead bushes in the desert | Yes | none | 14 | `5a33ebb` |
| 20 | Apple trees | Yes | none | 5 | `1265e9d` |
| 21 | Wild wheat | Yes | under 0.1 ms |  | `b5ba605` |
| 22 | Clay under water | Yes | none | 18 | `5f43cdd` |
| 23 | Caves that lead somewhere | Yes | +1.5 ms | 18 | `d010c95` |
| 24 | Gold and crystals only in caves | Yes | none | 23 | `9042ca9` |
| 25 | Chamber themes | Yes | +0.1 ms | 23 | `42e4a08` |
| 26 | Landmark system | Yes | about +1 ms, all landmarks | 18 | `8b0e1cf` |
| 27 | Ruined houses and stone circles | Yes | none | 26 | `838e64f` |
| 28 | Giant oaks | Yes | none | 26 | `48af63e` |
| 29 | Rock arches | Yes | none | 14, 26 | `c3a6790` |
| 30 | Oases | Yes | none | 13, 18, 26 | `29a7301` |
| 31 | Ice spikes | Maybe | none | 18, 26 | `7000ca3` |
| 32 | Broken bridges | Yes | none | 18, 26, 27 | `9f5a445` |
| 33 | Lost villages | Yes | none | 26, 27 | `5cbfbe6` |
| 34 | Overgrown farms | Yes | none | 26, 21 | `b3512ec` |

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

## Biomes

### 4. Fewer triangles in trees

Two leaf blocks side by side drew the wall between them twice. Now they draw it once. I compared pictures and see no difference.

**Opinion:** keep, trees are most of the triangles now.

### 5. Forest

Lowlands of oaks and birches with mushrooms. Trees now come in species, so birch logs are a new wood. Birch leaves are edited.

**Opinion:** keep. The other biomes use its tree species and its edited tiles.

![Forest](images/world_ideas/forest.jpg)

### 6. Birch meadow

Open cool plains with birches and four colors of flowers. The flowers are edited from Kenney's grass, and could become dyes or decoration.

**Opinion:** keep. The prettiest place to settle.

![Birch meadow](images/world_ideas/birch.jpg)

### 7. Pine forest

Dense dark pines on mossy hills. The most wood per step, on ground that is hard to build on. Leaves and moss are edited.

**Opinion:** keep.

![Pine forest](images/world_ideas/pine.jpg)

### 8. Autumn forest

Warm hills with orange trees, using a Kenney tile as is.

**Opinion:** keep, though it plays like the forest.

![Autumn forest](images/world_ideas/autumn.jpg)

### 9. Savanna

Hot flat land with dry grass and wide acacias. Great building ground, little wood. Grass and leaves are edited.

**Opinion:** keep.

![Savanna](images/world_ideas/savanna.jpg)

### 10. Snowfield and snowy forest

Frozen plains with almost no trees, and frozen hills full of snowy pines. The pine leaves are edited.

**Opinion:** keep both.

![Snowfield and snowy forest](images/world_ideas/snowyforest.jpg)

### 11. Ice peaks

Mountains of snow over solid ice.

**Opinion:** keep, but it only adds a look for now.

![Ice peaks](images/world_ideas/icepeaks.jpg)

### 12. Frozen lake

Wide sheets of ice with small islands. Flat to cross, with little to live on.

**Opinion:** keep.

![Frozen lake](images/world_ideas/frozenlake.jpg)

### 13. Marsh

A maze of shallow ponds, mud, reeds and mushrooms. Awkward to build in, so bridges and filled ground matter. Mud and reeds are edited.

**Opinion:** keep.

![Marsh](images/world_ideas/marsh.jpg)

### 14. Red canyon and mesa

Terraced cliffs with level bands of colored rock, in hot hills and mountains. Four new building stones. Most colors are edited.

**Opinion:** keep. The most striking place in the world, and a good reason to travel.

![Red canyon and mesa](images/world_ideas/canyon.jpg)

### 15. Blossom grove

Warm open plains with pink blossom trees and white flowers. The leaves are edited.

**Opinion:** keep. Easy ground to build on and a town would look great there.

![Blossom grove](images/world_ideas/blossom.jpg)

### 16. Jungle

Dense tall trees with hanging leaves, bushes and thick grass, in warm lowlands. It takes over part of what was desert. Lots of wood, almost no free ground.

**Opinion:** keep. The leaves use a Kenney tile as is.

![Jungle](images/world_ideas/jungle.jpg)

### 17. Volcanic land and volcanoes

Warm mountains of dark basalt split by glowing cracks, with some cones up to 30 blocks high and magma in the crater. Magma is a solid block for now: it does not flow, burn or light up. The basalt is edited, the magma is a Kenney tile.

**Opinion:** keep. A natural home for a late game heat or metal industry.

![Volcanic land and volcanoes](images/world_ideas/volcanic.jpg)

## Water

### 18. Rivers and swimming

Rivers wind through every biome at one water level. They cut valleys through hills and mountains, which gives roads a natural way through, and they need a bridge to cross on foot. They freeze in the cold. You can swim, dive and climb out. Water does not flow, but it fills a hole dug right beside it.

**Opinion:** keep. This changes the map the most, and the tier 2 water wheel needs a river.

![Rivers and swimming](images/world_ideas/rivers.jpg)

### 19. Cactus and dead bushes in the desert

The desert was bare. Both use Kenney tiles as they are.

**Opinion:** keep.

![Cactus and dead bushes in the desert](images/world_ideas/desert.jpg)

## Things to gather

### 20. Apple trees

One tree in four in plains and hills. Breaking the leaves often gives an apple, the first food of tier 1. The apple icon is from Kenney, the leaves tile is edited.

**Opinion:** keep, or change how the apple drops. Nothing can be eaten yet.

![Apple trees](images/world_ideas/gathering.jpg)

### 21. Wild wheat

Patches in plains, birch meadows and blossom groves that give wheat and seeds, so a farm can start. New plants that grow in patches need only one data file. See the picture above.

**Opinion:** keep.

### 22. Clay under water

Darker patches of clay on river beds and lake floors. It gives a reason to go to the water, and could become bricks. The tile is edited.

**Opinion:** keep, once bricks have a use. Hard to spot from above.

![Clay under water](images/world_ideas/clay.jpg)

## Underground

### 23. Caves that lead somewhere

About one cave per 190 blocks. Each opens on the surface, winds down at a slope you can walk, sometimes forks, and always ends in a chamber with a normal or pure node. None opens within 90 blocks of the start.

**Opinion:** keep. They are not dark, because the game has no light sources yet: that needs its own work.

![Caves that lead somewhere](images/world_ideas/caves.jpg)

### 24. Gold and crystals only in caves

Gold ore, red crystal and blue crystal nodes never appear on the surface. Only cave chambers hold them, so caves give something nothing else does. They can be mined, but no recipe uses them yet.

**Opinion:** keep, or change which ores are cave-only.

### 25. Chamber themes

Each chamber has a look of its own: mushroom garden, pool, ice and others.

**Opinion:** keep.

![Chamber themes](images/world_ideas/chambers.jpg)

![Chamber themes](images/world_ideas/chambers2.jpg)

## Landmarks

### 26. Landmark system

Places one large feature at most per 144×144 cell, on flat dry ground, away from ore nodes and from the start. A new landmark is one script and one data file.

**Opinion:** keep. Every landmark below needs it, and it is the natural way to add more.

### 27. Ruined houses and stone circles

Crumbling brick walls around a plank floor, and rings of standing stones. They bring planks, stone bricks and mossy bricks, which players can also build with. The mossy brick is edited.

**Opinion:** keep. You decide whether earlier people fit the story of the game.

![Ruined houses and stone circles](images/world_ideas/landmarks_buildings.jpg)

### 28. Giant oaks

Rare huge trees in the forests, visible from far away.

**Opinion:** keep. Good for finding your way.

![Giant oaks](images/world_ideas/landmarks_trees.jpg)

### 29. Rock arches

Natural stone arches in the mountains, and red ones in the canyon.

**Opinion:** keep.

![Rock arches](images/world_ideas/landmarks_arches.jpg)

### 30. Oases

A pond, grass and palms in the middle of the desert. The picture also shows ice spikes.

**Opinion:** keep. It makes a desert town possible.

![Oases](images/world_ideas/landmarks_oasis.jpg)

### 31. Ice spikes

Clusters of tall ice spikes in frozen flat land.

**Opinion:** pretty, but the weakest of the landmarks.

### 32. Broken bridges

Old stone bridges over rivers with the middle fallen in. Three to five blocks fix one.

**Opinion:** keep. One of my favorites: it makes the player want a road there.

![Broken bridges](images/world_ideas/bridge.jpg)

### 33. Lost villages

Four ruined houses around a well, joined by worn gravel paths. The picture also shows an overgrown farm.

**Opinion:** keep. A natural place for a second town.

![Lost villages](images/world_ideas/village.jpg)

### 34. Overgrown farms

A fenced field of wild wheat with a water channel.

**Opinion:** keep. It shows the player what a farm looks like before they build one.
