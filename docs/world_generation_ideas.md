# World generation ideas: pick what to keep

Everything here was built on one branch while Roch was away. Nothing is on master.

**To drop an idea,** revert its commits (`git revert <commit>`), then run `make snapshots`.
The recorded snapshots have their own commits, so they never get in the way of a revert.
A dropped biome leaves its place to plains, hills, mountains or desert.
"Needs" lists ideas that must stay for this one to work.

**Speed.** Generating one 16×16 column of the world (9 chunks), then building its meshes, took
**8.9 + 3.8 ms** before this branch. It now takes **6.1 + 6.6 ms**. The cost given for an idea is what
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
| 4 | Forest | Yes | +1.1 ms, all trees | 2 | `df1dbc8`, `b53937e` |
| 5 | Birch meadow | Yes | none | 4 | `3809e3a` |
| 6 | Pine forest | Yes | none | 4 | `f10713a` |
| 7 | Autumn forest | Yes | none | 4 | `92b0a88` |
| 8 | Savanna | Yes | none | 4 | `12aaac2` |
| 9 | Snowfield and snowy forest | Yes | none | 4 | `e059dbf` |
| 10 | Ice peaks | Yes | none | 2, 14 | `49c2893` |
| 11 | Frozen lake | Yes | none | 9, 14 | `f73596c` |
| 12 | Marsh | Yes | none | 6, 14 | `6e4488c` |
| 13 | Red canyon and mesa | Yes | none | 2 | `ef6b9af` |
| 14 | Rivers and swimming | Yes | under 0.1 ms | 2 | `e607958`, `b1c8323` |
| 15 | Cactus and dead bushes in the desert | Yes | none | 13 | `5a33ebb` |
| 16 | Caves that lead somewhere | Yes | +1.5 ms | 14 | `d010c95` |
| 17 | Gold and crystals only in caves | Yes | none | 16 | `9042ca9` |
| 18 | Chamber themes | Yes | +0.1 ms | 16 | `42e4a08` |
| 19 | Landmark system | Yes | about +1 ms, all landmarks | 14 | `8b0e1cf` |
| 20 | Ruined houses and stone circles | Yes | none | 19 | `838e64f` |
| 21 | Giant oaks | Yes | none | 19 | `48af63e` |
| 22 | Rock arches | Yes | none | 13, 19 | `c3a6790` |
| 23 | Oases | Yes | none | 12, 14, 19 | `29a7301` |
| 24 | Ice spikes | Maybe | none | 14, 19 | `7000ca3` |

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

### 4. Forest

Lowlands of oaks and birches with mushrooms. Trees now come in species, so birch logs are a new wood. Birch leaves are edited.

**Opinion:** keep. The other biomes use its tree species and its edited tiles.

![Forest](images/world_ideas/forest.jpg)

### 5. Birch meadow

Open cool plains with birches and four colors of flowers. The flowers are edited from Kenney's grass, and could become dyes or decoration.

**Opinion:** keep. The prettiest place to settle.

![Birch meadow](images/world_ideas/birch.jpg)

### 6. Pine forest

Dense dark pines on mossy hills. The most wood per step, on ground that is hard to build on. Leaves and moss are edited.

**Opinion:** keep.

![Pine forest](images/world_ideas/pine.jpg)

### 7. Autumn forest

Warm hills with orange trees, using a Kenney tile as is.

**Opinion:** keep, though it plays like the forest.

![Autumn forest](images/world_ideas/autumn.jpg)

### 8. Savanna

Hot flat land with dry grass and wide acacias. Great building ground, little wood. Grass and leaves are edited.

**Opinion:** keep.

![Savanna](images/world_ideas/savanna.jpg)

### 9. Snowfield and snowy forest

Frozen plains with almost no trees, and frozen hills full of snowy pines. The pine leaves are edited.

**Opinion:** keep both.

![Snowfield and snowy forest](images/world_ideas/snowyforest.jpg)

### 10. Ice peaks

Mountains of snow over solid ice.

**Opinion:** keep, but it only adds a look for now.

![Ice peaks](images/world_ideas/icepeaks.jpg)

### 11. Frozen lake

Wide sheets of ice with small islands. Flat to cross, with little to live on.

**Opinion:** keep.

![Frozen lake](images/world_ideas/frozenlake.jpg)

### 12. Marsh

A maze of shallow ponds, mud, reeds and mushrooms. Awkward to build in, so bridges and filled ground matter. Mud and reeds are edited.

**Opinion:** keep.

![Marsh](images/world_ideas/marsh.jpg)

### 13. Red canyon and mesa

Terraced cliffs with level bands of colored rock, in hot hills and mountains. Four new building stones. Most colors are edited.

**Opinion:** keep. The most striking place in the world, and a good reason to travel.

![Red canyon and mesa](images/world_ideas/canyon.jpg)

## Water

### 14. Rivers and swimming

Rivers wind through every biome at one water level. They cut valleys through hills and mountains, which gives roads a natural way through, and they need a bridge to cross on foot. They freeze in the cold. You can swim, dive and climb out. Water does not flow, but it fills a hole dug right beside it.

**Opinion:** keep. This changes the map the most, and the tier 2 water wheel needs a river.

![Rivers and swimming](images/world_ideas/rivers.jpg)

### 15. Cactus and dead bushes in the desert

The desert was bare. Both use Kenney tiles as they are.

**Opinion:** keep.

![Cactus and dead bushes in the desert](images/world_ideas/desert.jpg)

## Underground

### 16. Caves that lead somewhere

About one cave per 190 blocks. Each opens on the surface, winds down at a slope you can walk, sometimes forks, and always ends in a chamber with a normal or pure node. None opens within 90 blocks of the start.

**Opinion:** keep. They are not dark, because the game has no light sources yet: that needs its own work.

![Caves that lead somewhere](images/world_ideas/caves.jpg)

### 17. Gold and crystals only in caves

Gold ore, red crystal and blue crystal nodes never appear on the surface. Only cave chambers hold them, so caves give something nothing else does. They can be mined, but no recipe uses them yet.

**Opinion:** keep, or change which ores are cave-only.

### 18. Chamber themes

Each chamber has a look of its own: mushroom garden, pool, ice and others.

**Opinion:** keep.

![Chamber themes](images/world_ideas/chambers.jpg)

![Chamber themes](images/world_ideas/chambers2.jpg)

## Landmarks

### 19. Landmark system

Places one large feature at most per 144×144 cell, on flat dry ground, away from ore nodes and from the start. A new landmark is one script and one data file.

**Opinion:** keep. Every landmark below needs it, and it is the natural way to add more.

### 20. Ruined houses and stone circles

Crumbling brick walls around a plank floor, and rings of standing stones. They bring planks, stone bricks and mossy bricks, which players can also build with. The mossy brick is edited.

**Opinion:** keep. You decide whether earlier people fit the story of the game.

![Ruined houses and stone circles](images/world_ideas/landmarks_buildings.jpg)

### 21. Giant oaks

Rare huge trees in the forests, visible from far away.

**Opinion:** keep. Good for finding your way.

![Giant oaks](images/world_ideas/landmarks_trees.jpg)

### 22. Rock arches

Natural stone arches in the mountains, and red ones in the canyon.

**Opinion:** keep.

![Rock arches](images/world_ideas/landmarks_arches.jpg)

### 23. Oases

A pond, grass and palms in the middle of the desert. The picture also shows ice spikes.

**Opinion:** keep. It makes a desert town possible.

![Oases](images/world_ideas/landmarks_oasis.jpg)

### 24. Ice spikes

Clusters of tall ice spikes in frozen flat land.

**Opinion:** pretty, but the weakest of the landmarks.
