@tool
class_name BiomeRegistry extends Object

static var base_dir: String = "res://world/generation/biomes/data"

static var biomes: Array[BiomeDefinition]
## Indexed by id: null where no biome has that id.
static var _biomes_by_id: Array[BiomeDefinition]
static var max_layers_over_stone: int

static func _static_init() -> void:
	biomes = []
	biomes.assign(Array(ResourceLoader.list_directory(base_dir)) \
		.filter(func(file: String): return file.ends_with(".tres")) \
		.map(func(file: String): return ResourceLoader.load(base_dir + "/" + file, "BiomeDefinition")))
	biomes.sort_custom(func(a: BiomeDefinition, b: BiomeDefinition) -> bool: return a.id < b.id)

	_biomes_by_id = []
	_biomes_by_id.resize(biomes[-1].id + 1)
	for biome: BiomeDefinition in biomes:
		assert(_biomes_by_id[biome.id] == null, "Cannot register biome %s because id %s is already taken" % [biome.name, biome.id])
		_biomes_by_id[biome.id] = biome
		max_layers_over_stone = maxi(max_layers_over_stone, 1 + biome.below_block_layers)

static func get_biome(id: int) -> BiomeDefinition:
	return _biomes_by_id[id]

## Biome ids by landform * climate_count + climate.
static func build_grid(landform_count: int, climate_count: int) -> PackedInt32Array:
	var grid: PackedInt32Array = PackedInt32Array()
	grid.resize(landform_count * climate_count)
	grid.fill(-1)
	for biome: BiomeDefinition in biomes:
		for climate: int in biome.climates:
			assert(grid[biome.landform * climate_count + climate] == -1, "Biome %s claims a taken cell" % biome.name)
			grid[biome.landform * climate_count + climate] = biome.id
	for biome: BiomeDefinition in biomes:
		if not biome.climates.is_empty():
			continue
		for climate: int in climate_count:
			var cell: int = biome.landform * climate_count + climate
			if grid[cell] == -1:
				grid[cell] = biome.id
	assert(not grid.has(-1), "Each landform needs a biome with no climates, to fill the gaps")
	return grid
