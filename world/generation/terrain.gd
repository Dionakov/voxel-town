@tool
class_name Terrain
## The numbers that shape the terrain: change them here. What stands on it (trees, nodes, caves,
## landmarks) keeps its own.

# Heights: the y of the first air block. Fractions are rounded once everything is carved.

const MIN_SURFACE_HEIGHT: int = 57
const MAX_SURFACE_HEIGHT: int = 128
const WATER_LEVEL: int = 63
const RIVER_BED_HEIGHT: float = 57.0
const RIVER_BANK_HEIGHT: float = 63.6
const LAKE_BED_HEIGHT: float = 57.0
const LAKE_ISLAND_HEIGHT: float = 67.0
const RAVINE_FLOOR_HEIGHT: float = 66.0
const RAVINE_MAX_DEPTH: float = 28.0
## Lower ground stays whole: the crack would be too shallow to matter.
const RAVINE_LOWEST_GROUND: float = 73.0
const RAVINE_FULL_DEPTH_GROUND: float = 78.0
## Below this layer of chunks everything is deep stone; the layer itself mixes both stones.
const DEEP_STONE_CHUNK_Y: int = 2

# Biomes

const LANDFORM_COUNT: int = 4
const CLIMATE_COUNT: int = 5
## A noise rarely goes near -1 or 1, where the first and last biomes are: stretching it gives them
## a fair share, and a core (clamped to the end) where they're fully themselves.
const LANDFORM_NOISE_STRETCH: float = 1.4
const CLIMATE_NOISE_STRETCH: float = 1.9
## Mixes the blocks of two biomes along their border, instead of a clean line.
const LANDFORM_JITTER: float = 0.06
const CLIMATE_JITTER: float = 0.03
## The heights of two neighboring cells blend between these points on the way from one to the next.
## The border is halfway, at 0.5. A wider blend makes gentler slopes, a narrower one makes cliffs.
const BLEND_START: float = 0.4
const BLEND_END: float = 0.6

# The world center

const STARTS_TRIED: int = 4000
const START_TRY_DISTANCE: float = 100_000.0
## The world center is at least this far from any other biome, but another one is within reach.
const START_CLEAR_RADIUS: int = 24
const START_VARIETY_RADIUS: int = 160
const MIN_BIOMES_NEAR_START: int = 3
## Wood is the first thing the player needs.
const WOODED_TREE_DENSITY: float = 0.5

# Rivers. Widths are in noise units, about 1 per 200 blocks.

const RIVER_HALF_WIDTH: float = 0.035
const RIVER_VALLEY_HALF_WIDTH: float = 0.09
## Higher ground gets a wider valley, or its walls would be cliffs.
const RIVER_VALLEY_WIDENING_PER_BLOCK: float = 0.0035
## The lower, the more clay under water.
const CLAY_NOISE_THRESHOLD: float = 0.3

# Lakes. In noise units: the ground starts to slope down, reaches the bed, then rises to an island.

const LAKE_SHORE_START: float = 0.37
const LAKE_SHORE_END: float = 0.47
const LAKE_ISLAND_START: float = 0.58
const LAKE_ISLAND_END: float = 0.66

# Ravines. In noise units.

## The flat floor, then the walls.
const RAVINE_FLOOR_HALF_WIDTH: float = 0.026
const RAVINE_TOP_HALF_WIDTH: float = 0.045
## Along the crack, a slower noise decides where it opens. The ends are ramps.
const RAVINE_OPENING_START: float = 0.05
const RAVINE_OPENING_END: float = 0.22
