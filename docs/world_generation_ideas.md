# World generation ideas: pick what to keep

Everything here was built on one branch while Roch was away. Nothing is on master.
Each idea has its own commits. To drop one, revert its commits, then run `make snapshots`
(the recorded terrain always changes, so that file will conflict: keep either side).

**Speed.** "Cost" is the time to generate one 16×16 column of the world, all 9 chunks.
Before this branch it was **9.2 ms**, and building the meshes took 3.8 ms more.

## Groundwork

These two carry everything else, so keep them if you keep any new biome.

| Idea | What it does | Cost | Opinion |
|---|---|---|---|
| Plan each column once | The 9 chunks of a column shared no work. Now they do. Same terrain. | 9.2 → 3.0 ms | Keep, even if you drop all the rest |
| Biome grid and better start | Biomes depend on the landform (mountains to lowlands) **and** the climate (frozen to hot). Every world used to start on the same plains/hills border; now each starts in open plains with other biomes about 160 blocks away. | 3.2 ms | Keep |

Old test worlds will look different, because the terrain rules changed.
