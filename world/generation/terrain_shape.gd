@tool
class_name TerrainShape extends RefCounted
## Where the biomes are and how high the ground is, for any column of the world.
## A column's surface height is the y of its first air block.

const MAX_HEIGHT: int = 128
const MIN_HEIGHT: int = 64
## The biome noise rarely goes near -1 or 1, where the first and last biomes are: stretching it
## gives them a fair share, and a core (clamped to the end) where they're fully themselves.
const BIOME_NOISE_STRETCH: float = 1.4

## Own copies of the noises: setting this generator's seed must not change the shared
## resources, or two generators (game, terrain lab, tests) would overwrite each other's seed.
var _biome_noise: FastNoiseLite
var _height_noises: Array[FastNoiseLite] = []

func _init(noise_seed: int) -> void:
	_biome_noise = (load("res://world/generation/biome_noise.tres") as FastNoiseLite).duplicate()
	_biome_noise.seed = noise_seed
	_height_noises.resize(BiomeRegistry.biomes.size())
	for biome: BiomeDefinition in BiomeRegistry.biomes:
		var height_noise: FastNoiseLite = biome.height_noise.duplicate()
		height_noise.seed = noise_seed + 1 + biome.id
		_height_noises[biome.id] = height_noise

## x: the surface height, y: the biome id. Both at once, because they share the slow biome noise.
func sample(block_x: int, block_z: int) -> Vector2i:
	var biome_value: float = get_biome_value(block_x, block_z)
	return Vector2i(get_surface_height_at(biome_value, block_x, block_z), get_biome_at(biome_value).id)

## 0 .. biome count - 1. The integer part picks the biomes, the fraction blends them.
func get_biome_value(block_x: int, block_z: int) -> float:
	var stretched_noise: float = clampf(_biome_noise.get_noise_2d(block_x, block_z) * BIOME_NOISE_STRETCH, -1.0, 1.0)
	return (stretched_noise + 1) / 2 * (BiomeRegistry.biomes.size() - 1)

func get_biome(block_x: int, block_z: int) -> BiomeDefinition:
	return get_biome_at(get_biome_value(block_x, block_z))

func get_biome_at(biome_value: float) -> BiomeDefinition:
	return BiomeRegistry.get_biome_by_value(roundi(biome_value))

func get_surface_height(block_x: int, block_z: int) -> int:
	return get_surface_height_at(get_biome_value(block_x, block_z), block_x, block_z)

## Takes the biome value so a caller that already has it doesn't sample the biome noise again.
func get_surface_height_at(biome_value: float, block_x: int, block_z: int) -> int:
	var weight: float = smoothstep(0.4, 0.6, biome_value - floorf(biome_value))
	var lower_biome: BiomeDefinition = BiomeRegistry.get_biome_by_value(floori(biome_value))
	# Far from a border only one biome counts: skip the other noise.
	if weight == 0.0:
		return roundi(_get_biome_height(lower_biome, biome_value, block_x, block_z))
	var upper_biome: BiomeDefinition = BiomeRegistry.get_biome_by_value(ceili(biome_value))
	if weight == 1.0:
		return roundi(_get_biome_height(upper_biome, biome_value, block_x, block_z))
	var lower_height: float = _get_biome_height(lower_biome, biome_value, block_x, block_z)
	var upper_height: float = _get_biome_height(upper_biome, biome_value, block_x, block_z)
	return roundi(lerpf(lower_height, upper_height, weight))

func _get_biome_height(biome: BiomeDefinition, biome_value: float, block_x: int, block_z: int) -> float:
	return biome.get_height(_height_noises[biome.id].get_noise_2d(block_x, block_z), biome_value)
