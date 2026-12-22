@tool
class_name TerrainShape extends RefCounted
## Where the biomes are and how high the ground is, for any column of the world.
## A column's surface height is the y of its first air block.
##
## Biomes sit on a grid: the landform (mountains, hills, plains, lowlands) changes every ~100
## blocks, the climate (frozen, cool, mild, warm, hot) much more slowly. Each biome claims cells.

const MAX_HEIGHT: int = 128
const MIN_HEIGHT: int = 57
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

const _START_SALT: int = 0x57a4
const STARTS_TRIED: int = 4000
const START_TRY_DISTANCE: float = 100_000.0
## The world center is at least this far from any other biome, but another one is within reach.
const START_CLEAR_RADIUS: int = 24
const START_VARIETY_RADIUS: int = 160
const MIN_BIOMES_NEAR_START: int = 3

## Own copies of the noises: setting this generator's seed must not change the shared
## resources, or two generators (game, terrain lab, tests) would overwrite each other's seed.
var _landform_noise: FastNoiseLite
var _climate_noise: FastNoiseLite
## Indexed by biome id.
var _height_noises: Array[FastNoiseLite] = []
var _biome_ids_by_cell: PackedInt32Array
var _rivers: RiverCarver
var _lakes: LakeCarver
var _ravines: RavineCarver

func _init(noise_seed: int) -> void:
	_biome_ids_by_cell = BiomeRegistry.build_grid(LANDFORM_COUNT, CLIMATE_COUNT)
	_landform_noise = (load("res://world/generation/biome_noise.tres") as FastNoiseLite).duplicate()
	_landform_noise.seed = noise_seed
	_climate_noise = (load("res://world/generation/climate_noise.tres") as FastNoiseLite).duplicate()
	_climate_noise.seed = noise_seed - 1
	_height_noises.resize(BiomeRegistry.biomes[-1].id + 1)
	for biome: BiomeDefinition in BiomeRegistry.biomes:
		var height_noise: FastNoiseLite = biome.height_noise.duplicate()
		height_noise.seed = noise_seed + 1 + biome.id
		_height_noises[biome.id] = height_noise
	_rivers = RiverCarver.new(noise_seed)
	_lakes = LakeCarver.new(noise_seed)
	_ravines = RavineCarver.new(noise_seed)
	_move_to_a_good_start(noise_seed)

## x: the surface height, y: the biome id. Both at once, because they share the slow noises.
func sample(block_x: int, block_z: int) -> Vector2i:
	var landform: float = _get_landform(block_x, block_z)
	var climate: float = _get_climate(block_x, block_z)
	var height: float = _rivers.carve(_get_height(landform, climate, block_x, block_z), block_x, block_z)
	height = _lakes.carve(height, block_x, block_z)
	height = _ravines.carve(height, block_x, block_z)
	return Vector2i(roundi(height), _get_biome_id(landform, climate, block_x, block_z))

func get_biome(block_x: int, block_z: int) -> BiomeDefinition:
	return BiomeRegistry.get_biome(_get_biome_id(_get_landform(block_x, block_z), _get_climate(block_x, block_z), block_x, block_z))

func get_surface_height(block_x: int, block_z: int) -> int:
	return sample(block_x, block_z).x

## Cheap: skips the height of the ground, so some low ground passes for a ravine.
func is_in_ravine(block_x: int, block_z: int) -> bool:
	return _ravines.is_open_at(block_x, block_z)

## 0 .. LANDFORM_COUNT - 1. The integer part picks the rows, the fraction blends them.
func _get_landform(block_x: int, block_z: int) -> float:
	var stretched_noise: float = clampf(_landform_noise.get_noise_2d(block_x, block_z) * LANDFORM_NOISE_STRETCH, -1.0, 1.0)
	return (stretched_noise + 1.0) / 2.0 * (LANDFORM_COUNT - 1)

func _get_climate(block_x: int, block_z: int) -> float:
	var stretched_noise: float = clampf(_climate_noise.get_noise_2d(block_x, block_z) * CLIMATE_NOISE_STRETCH, -1.0, 1.0)
	return (stretched_noise + 1.0) / 2.0 * (CLIMATE_COUNT - 1)

## The biome of the nearest cell. The jitter moves each column a little, at random and always the
## same way, so that near a border some columns fall on the other side.
func _get_biome_id(landform: float, climate: float, block_x: int, block_z: int) -> int:
	var column_hash: int = hash(Vector2i(block_x, block_z))
	var landform_jitter: float = (HashRandom.get_byte_fraction(column_hash, 0) - 0.5) * LANDFORM_JITTER
	var climate_jitter: float = (HashRandom.get_byte_fraction(column_hash, 1) - 0.5) * CLIMATE_JITTER
	var row: int = clampi(roundi(landform + landform_jitter), 0, LANDFORM_COUNT - 1)
	var column: int = clampi(roundi(climate + climate_jitter), 0, CLIMATE_COUNT - 1)
	return _biome_ids_by_cell[row * CLIMATE_COUNT + column]

## Blends the biomes of the 4 cells around, sharply: far from a border only one counts.
func _get_height(landform: float, climate: float, block_x: int, block_z: int) -> float:
	var weight: float = smoothstep(BLEND_START, BLEND_END, landform - floorf(landform))
	if weight == 0.0:
		return _get_row_height(floori(landform), landform, climate, block_x, block_z)
	if weight == 1.0:
		return _get_row_height(ceili(landform), landform, climate, block_x, block_z)
	return lerpf(
		_get_row_height(floori(landform), landform, climate, block_x, block_z),
		_get_row_height(ceili(landform), landform, climate, block_x, block_z),
		weight)

func _get_row_height(row: int, landform: float, climate: float, block_x: int, block_z: int) -> float:
	var colder_id: int = _biome_ids_by_cell[row * CLIMATE_COUNT + floori(climate)]
	var warmer_id: int = _biome_ids_by_cell[row * CLIMATE_COUNT + ceili(climate)]
	var weight: float = smoothstep(BLEND_START, BLEND_END, climate - floorf(climate))
	if weight == 0.0 or colder_id == warmer_id:
		return _get_biome_height(colder_id, landform, block_x, block_z)
	if weight == 1.0:
		return _get_biome_height(warmer_id, landform, block_x, block_z)
	return lerpf(
		_get_biome_height(colder_id, landform, block_x, block_z),
		_get_biome_height(warmer_id, landform, block_x, block_z),
		weight)

func _get_biome_height(biome_id: int, landform: float, block_x: int, block_z: int) -> float:
	return BiomeRegistry.get_biome(biome_id).get_height(_height_noises[biome_id].get_noise_2d(block_x, block_z), landform)

## Noises are 0 at their origin for every seed, so every world used to start on the same border
## between the middle biomes. Shifts the noises until the world center is a good place to settle.
func _move_to_a_good_start(noise_seed: int) -> void:
	var rng: RandomNumberGenerator = RandomNumberGenerator.new()
	rng.seed = hash(Vector2i(noise_seed, _START_SALT))
	for start_index: int in STARTS_TRIED:
		var shift: Vector3 = Vector3(
			roundf(rng.randf_range(-START_TRY_DISTANCE, START_TRY_DISTANCE)),
			roundf(rng.randf_range(-START_TRY_DISTANCE, START_TRY_DISTANCE)),
			0.0)
		_landform_noise.offset = shift
		_climate_noise.offset = shift
		_rivers.move_noise(shift)
		_lakes.move_noise(shift)
		_ravines.move_noise(shift)
		for height_noise: FastNoiseLite in _height_noises:
			if height_noise:
				height_noise.offset = shift
		if _is_center_a_good_start():
			return
	push_warning("No good start found for seed %d" % noise_seed)

func _is_center_a_good_start() -> bool:
	if not get_biome(0, 0).is_good_start or get_surface_height(0, 0) <= RiverCarver.WATER_LEVEL:
		return false
	var nearby_biomes: Dictionary[BiomeDefinition, bool] = {}
	for step: int in 8:
		var direction: Vector2 = Vector2.from_angle(step * TAU / 8.0)
		var close: Vector2i = Vector2i(direction * START_CLEAR_RADIUS)
		if not get_biome(close.x, close.y).is_good_start or get_surface_height(close.x, close.y) <= RiverCarver.WATER_LEVEL:
			return false
		var far: Vector2i = Vector2i(direction * START_VARIETY_RADIUS)
		nearby_biomes[get_biome(far.x, far.y)] = true
	return nearby_biomes.size() >= mini(MIN_BIOMES_NEAR_START, BiomeRegistry.biomes.size())
