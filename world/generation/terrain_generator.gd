@tool
class_name TerrainGenerator extends RefCounted

const MAX_HEIGHT: int = 128
const MIN_HEIGHT: int = 64
## The biome noise rarely goes near -1 or 1, where the first and last biomes are: stretching it
## gives them a fair share, and a core (clamped to the end) where they're fully themselves.
const BIOME_NOISE_STRETCH: float = 1.4

const TREE_CELL_SIZE: int = 8
const CANOPY_RADIUS: int = 2
const MIN_TRUNK_HEIGHT: int = 4
const MAX_TRUNK_HEIGHT: int = 6
const MAX_TREE_HEIGHT: int = MAX_TRUNK_HEIGHT + 1
const TREE_REACH: int = ChunkData.PAD_SIZE + CANOPY_RADIUS

## 11.2: one hard-coded node, its footprint across four chunks. 11.5 replaces it.
const TEST_NODE_COLUMN: Vector2i = Vector2i(15, 15)
const TEST_NODE_BLOCK_ID: int = 14 # Copper node - Pure

class TreePlan:
	var base: Vector3i
	var trunk_height: int

	func _init(tree_base: Vector3i, tree_trunk_height: int) -> void:
		base = tree_base
		trunk_height = tree_trunk_height

var _seed: int
## Own copies of the noises: setting this generator's seed must not change the shared
## resources, or two generators (game, terrain lab, tests) would overwrite each other's seed.
var _biome_noise: FastNoiseLite
var _height_noises: Array[FastNoiseLite] = []

static var empty_chunk: ChunkData
static var stone_chunk: ChunkData

static func _static_init() -> void:
	empty_chunk = build_chunk_data_filled_with(ChunkData.AIR_ID)
	stone_chunk = build_chunk_data_filled_with(ChunkData.STONE_ID)

func _init(noise_seed: int):
	_seed = noise_seed
	_biome_noise = (load("res://world/generation/biome_noise.tres") as FastNoiseLite).duplicate()
	_biome_noise.seed = _seed
	_height_noises.resize(BiomeRegistry.biomes.size())
	for biome: BiomeDefinition in BiomeRegistry.biomes:
		var height_noise: FastNoiseLite = biome.height_noise.duplicate()
		height_noise.seed = _seed + 1 + biome.id
		_height_noises[biome.id] = height_noise
		# Templates don't depend on the seed, so rebuilding them on the shared biome is harmless.
		biome.build_column_templates()

func get_surface_height(block_x: int, block_z: int) -> int:
	return _get_surface_height_for(get_biome_value(block_x, block_z), block_x, block_z)

## Takes the biome value so a caller that already has it doesn't sample the biome noise again.
func _get_surface_height_for(biome_value: float, block_x: int, block_z: int) -> int:
	var weight: float = smoothstep(0.4, 0.6, biome_value - floorf(biome_value))
	var lower_biome: BiomeDefinition = BiomeRegistry.get_biome_by_value(floori(biome_value))
	# Far from a border only one biome counts: skip the other noise.
	if weight == 0.0:
		return roundi(_get_biome_height(lower_biome, biome_value, block_x, block_z))
	var upper_biome: BiomeDefinition = BiomeRegistry.get_biome_by_value(ceili(biome_value))
	if weight == 1.0:
		return roundi(_get_biome_height(upper_biome, biome_value, block_x, block_z))
	return roundi(lerpf(_get_biome_height(lower_biome, biome_value, block_x, block_z), _get_biome_height(upper_biome, biome_value, block_x, block_z), weight))

func _get_biome_height(biome: BiomeDefinition, biome_value: float, block_x: int, block_z: int) -> float:
	return biome.get_height(_height_noises[biome.id].get_noise_2d(block_x, block_z), biome_value)

func get_biomes(block_x: int, block_z: int) -> Array[BiomeDefinition]:
	var biome_value: float = get_biome_value(block_x, block_z)
	return [BiomeRegistry.get_biome_by_value(floori(biome_value)), BiomeRegistry.get_biome_by_value(ceili(biome_value))]

func get_biome(block_x: int, block_z: int) -> BiomeDefinition:
	return BiomeRegistry.get_biome_by_value(roundi(get_biome_value(block_x, block_z)))

func get_biome_value(block_x: int, block_z: int) -> float:
	var stretched_noise: float = clampf(_biome_noise.get_noise_2d(block_x, block_z) * BIOME_NOISE_STRETCH, -1.0, 1.0)
	var biome_noise_value: float = (stretched_noise + 1) / 2
	biome_noise_value *= BiomeRegistry.biomes.size() - 1
	return biome_noise_value


static func build_chunk_data_filled_with(block_type: int) -> ChunkData:
	var blocks = PackedByteArray([])
	blocks.resize(ChunkData.DATA_BLOCK_COUNT)
	blocks.fill(block_type)
	var data: ChunkData = ChunkData.new(blocks, ChunkData.CHUNK_BLOCK_COUNT if block_type == ChunkData.AIR_ID else 0, false)
	data.is_enclosed = ChunkData.compute_is_enclosed(data)
	return data


func generate(chunk_position: Vector3i) -> ChunkData:
	var chunk_start: Vector3i = chunk_position * ChunkData.CHUNK_SIZE
	var chunk_end: Vector3i = (chunk_position + Vector3i.ONE) * ChunkData.CHUNK_SIZE - Vector3i.ONE

	# Chunk is above highest tree: just air. A node's top layer is at the surface, lower than a tree.
	if chunk_start.y > MAX_HEIGHT + ChunkData.PAD_SIZE + MAX_TREE_HEIGHT:
		return empty_chunk
	# Chunk max is below sea level - layers count other than stone: just stone. A node's bottom
	# layer replaces the top ground block, which is never stone this low.
	if chunk_end.y < MIN_HEIGHT - ChunkData.PAD_SIZE:
		return stone_chunk

	var blocks := PackedByteArray()

	var air_count: int = 0
	# Picked with the columns, written last: trees and nodes may take the spot.
	var plant_cells: Array[Vector3i] = []
	var plant_ids: PackedByteArray = PackedByteArray()
	var data_range = range(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE)
	for z in data_range:
		for x in data_range:
			var block_x = chunk_start.x + x
			var block_z = chunk_start.z + z
			var biome_value: float = get_biome_value(block_x, block_z)
			var terrain_height: int = _get_surface_height_for(biome_value, block_x, block_z)
			var biome: BiomeDefinition = BiomeRegistry.get_biome_by_value(roundi(biome_value))
			blocks.append_array(biome.generate(terrain_height, chunk_start.y, block_x, block_z))
			var plant_y: int = terrain_height - chunk_start.y
			if biome.ground_plant and plant_y == clampi(plant_y, 0, ChunkData.CHUNK_SIZE) \
					and _roll_ground_plant(block_x, block_z) < biome.ground_plant_density:
				plant_cells.append(Vector3i(x, plant_y, z))
				plant_ids.append(biome.ground_plant.id)

			var is_inner_column: bool = x == clampi(x, 0, ChunkData.CHUNK_SIZE - 1) and z == clampi(z, 0, ChunkData.CHUNK_SIZE - 1)
			if is_inner_column:
				# Blocks below the surface are solid: count them inside this chunk's 16 layers only.
				var solid_count: int = clampi(terrain_height - chunk_start.y, 0, ChunkData.CHUNK_SIZE)
				air_count += ChunkData.CHUNK_SIZE - solid_count

	# Nodes before trees: they overwrite the terrain, and trees only write over air.
	var node_anchors: Array[Vector3i] = []
	air_count -= _place_nodes(blocks, chunk_start, node_anchors)
	air_count -= _place_trees(blocks, chunk_start)
	air_count -= _place_ground_plants(blocks, plant_cells, plant_ids)

	var data: ChunkData = ChunkData.new(blocks, air_count, false)
	data.node_anchors = node_anchors
	data.is_enclosed = ChunkData.compute_is_enclosed(data)
	return data

## Writes every node touching the chunk, and lists the anchors inside it in node_anchors.
## Returns how many air blocks inside the chunk were filled.
func _place_nodes(blocks: PackedByteArray, chunk_start: Vector3i, node_anchors: Array[Vector3i]) -> int:
	var anchor: Vector3i = _get_node_anchor(TEST_NODE_COLUMN)
	var local_anchor: Vector3i = anchor - chunk_start
	if ChunkData.is_inside_chunk(local_anchor):
		node_anchors.append(local_anchor)
	return _put_node(blocks, local_anchor, TEST_NODE_BLOCK_ID)

## The anchor of a node whose footprint starts at this column: on the lowest of its columns'
## surfaces, one block down (the bottom layer replaces the top ground blocks).
func _get_node_anchor(column: Vector2i) -> Vector3i:
	var ground: int = MAX_HEIGHT + 1
	for dz: int in NodeFootprint.SIZE.z:
		for dx: int in NodeFootprint.SIZE.x:
			ground = mini(ground, get_surface_height(column.x + dx, column.y + dz))
	return Vector3i(column.x, ground - 1, column.y)

## Force-writes the footprint (whatever was there), inside the 18³ array only: the anchor block
## at local_anchor, fillers elsewhere. Returns how many air blocks inside the chunk it filled.
func _put_node(blocks: PackedByteArray, local_anchor: Vector3i, block_id: int) -> int:
	var filled: int = 0
	for cell: Vector3i in NodeFootprint.get_cells(local_anchor):
		if ChunkData.are_coords_out_of_bounds(cell):
			continue
		var index: int = ChunkData.coords_to_index(cell)
		if blocks[index] == ChunkData.AIR_ID and ChunkData.is_inside_chunk(cell):
			filled += 1
		blocks[index] = block_id if cell == local_anchor else ChunkData.NODE_FILLER_ID
	return filled

func _place_trees(blocks: PackedByteArray, chunk_start: Vector3i) -> int:
	var first_cell: Vector2i = _get_tree_cell(Vector2i(chunk_start.x, chunk_start.z) - Vector2i.ONE * TREE_REACH)
	var last_cell: Vector2i = _get_tree_cell(Vector2i(chunk_start.x, chunk_start.z) + Vector2i.ONE * (ChunkData.CHUNK_SIZE - 1 + TREE_REACH))
	var filled: int = 0
	for cell_z: int in range(first_cell.y, last_cell.y + 1):
		for cell_x: int in range(first_cell.x, last_cell.x + 1):
			var tree: TreePlan = _plan_tree(Vector2i(cell_x, cell_z))
			if tree:
				filled += _place_tree(blocks, tree.base - chunk_start, tree.trunk_height)
	return filled

func _get_tree_cell(column: Vector2i) -> Vector2i:
	return Vector2i(floori(column.x / float(TREE_CELL_SIZE)), floori(column.y / float(TREE_CELL_SIZE)))

func _plan_tree(cell: Vector2i) -> TreePlan:
	var rng: RandomNumberGenerator = RandomNumberGenerator.new()
	rng.seed = hash(Vector3i(cell.x, cell.y, _seed))
	var roll: float = rng.randf()
	var offset_x: int = rng.randi_range(0, TREE_CELL_SIZE - 1)
	var offset_z: int = rng.randi_range(0, TREE_CELL_SIZE - 1)
	var trunk_height: int = rng.randi_range(MIN_TRUNK_HEIGHT, MAX_TRUNK_HEIGHT)

	var column: Vector2i = cell * TREE_CELL_SIZE + Vector2i(offset_x, offset_z)
	var biome: BiomeDefinition = get_biome(column.x, column.y)
	if roll >= biome.tree_density:
		return null
	var base: Vector3i = Vector3i(column.x, get_surface_height(column.x, column.y), column.y)
	if not biome.allows_tree_at(base.y):
		return null
	return TreePlan.new(base, trunk_height)

func _place_tree(blocks: PackedByteArray, local_base: Vector3i, trunk_height: int) -> int:
	var filled: int = 0
	for y: int in trunk_height:
		filled += int(_put_block(blocks, local_base + Vector3i(0, y, 0), ChunkData.LOG_ID))
	filled += _place_leaf_layer(blocks, local_base + Vector3i(0, trunk_height - 2, 0), CANOPY_RADIUS)
	filled += _place_leaf_layer(blocks, local_base + Vector3i(0, trunk_height - 1, 0), CANOPY_RADIUS)
	filled += _place_leaf_layer(blocks, local_base + Vector3i(0, trunk_height, 0), CANOPY_RADIUS - 1)
	return filled

func _place_leaf_layer(blocks: PackedByteArray, local_center: Vector3i, radius: int) -> int:
	var filled: int = 0
	for z: int in range(-radius, radius + 1):
		for x: int in range(-radius, radius + 1):
			filled += int(_put_block(blocks, local_center + Vector3i(x, 0, z), ChunkData.LEAVES_ID))
	return filled

## 0..1, fixed per column and seed.
func _roll_ground_plant(block_x: int, block_z: int) -> float:
	return (hash(Vector4i(block_x, block_z, _seed, 0x9a55)) & 0xFFFF) / 65536.0

## Only on air above a grass block: a tree trunk or a node may have taken the spot.
## Returns how many air blocks inside the chunk it filled.
func _place_ground_plants(blocks: PackedByteArray, cells: Array[Vector3i], plant_ids: PackedByteArray) -> int:
	var filled: int = 0
	for i: int in cells.size():
		var index: int = ChunkData.coords_to_index(cells[i])
		if blocks[index] != ChunkData.AIR_ID or blocks[index - ChunkData.STRIDE_Y] != ChunkData.GRASS_ID:
			continue
		blocks[index] = plant_ids[i]
		filled += int(ChunkData.is_inside_chunk(cells[i]))
	return filled

func _put_block(blocks: PackedByteArray, local: Vector3i, block_id: int) -> bool:
	assert(block_id != ChunkData.AIR_ID, "Block id may not be air")
	if ChunkData.are_coords_out_of_bounds(local):
		return false

	var index: int = ChunkData.coords_to_index(local)
	match blocks[index]:
		ChunkData.AIR_ID:
			blocks[index] = block_id
			return ChunkData.is_inside_chunk(local)
		ChunkData.LEAVES_ID when block_id == ChunkData.LOG_ID:
			blocks[index] = block_id
	return false
