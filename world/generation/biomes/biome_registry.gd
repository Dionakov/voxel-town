@tool
class_name BiomeRegistry extends Object

static var base_dir: String = "res://world/generation/biomes/data"

static var biomes: Array[BiomeDefinition]
static var biomes_by_value: Array[BiomeDefinition]
static var max_layers_over_stone: int

static func _static_init() -> void:
	var unsorted_biomes = Array(ResourceLoader.list_directory(base_dir)) \
		.filter(func(file: String): return file.ends_with(".tres")) \
		.map(func(file: String): return ResourceLoader.load(base_dir + "/" + file, "BiomeDefinition"))

	biomes = []
	biomes.resize(unsorted_biomes.size())
	biomes_by_value.resize(unsorted_biomes.size())
	for biome: BiomeDefinition in unsorted_biomes:
		assert(biomes.get(biome.id) == null, "Cannot register biome %s because id %s is already taken" % [biome.name, biome.id])
		biomes.set(biome.id, biome)
		biomes_by_value.set(biome.biome_value, biome)
		max_layers_over_stone = maxi(max_layers_over_stone, 1 + biome.below_block_layers)

static func get_biome(id: int) -> BiomeDefinition:
	return biomes[id]

static func get_biome_by_value(biome_value: int) -> BiomeDefinition:
	return biomes_by_value[biome_value]
