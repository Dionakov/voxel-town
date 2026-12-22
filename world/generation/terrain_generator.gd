@tool
class_name TerrainGenerator extends RefCounted
## Builds a chunk's blocks: the biome columns, then the features drawn over them.

## Chunks entirely above this are air: a node's top layer is at the surface, lower than a tree.
const HIGHEST_BLOCK: int = TerrainShape.MAX_HEIGHT + ChunkData.PAD_SIZE + TreePlacer.MAX_HEIGHT
## Chunks entirely below this are stone: only the layers just under a surface are something
## else. A node's bottom layer replaces the top ground block, never stone this low.
const LOWEST_NON_STONE: int = TerrainShape.MIN_HEIGHT - ChunkData.PAD_SIZE

static var empty_chunk: ChunkData = ChunkData.filled_with(BlockRegistry.AIR_ID)
static var stone_chunk: ChunkData = ChunkData.filled_with(BlockRegistry.STONE_ID)

var _shape: TerrainShape
var _nodes: NodePlacer
var _trees: TreePlacer
var _ground_plants: GroundPlantPlacer

func _init(noise_seed: int) -> void:
	_shape = TerrainShape.new(noise_seed)
	_nodes = NodePlacer.new(noise_seed, _shape)
	_trees = TreePlacer.new(noise_seed, _shape)
	_ground_plants = GroundPlantPlacer.new(noise_seed)
	# Rebuilt here rather than once so the terrain lab picks up edited biomes. They don't
	# depend on the seed, so rebuilding them on the shared biomes is harmless.
	for biome: BiomeDefinition in BiomeRegistry.biomes:
		biome.build_column_templates()

func get_surface_height(block_x: int, block_z: int) -> int:
	return _shape.get_surface_height(block_x, block_z)

func get_biome(block_x: int, block_z: int) -> BiomeDefinition:
	return _shape.get_biome(block_x, block_z)

## The anchor of the nearest resource node.
func find_nearest_node(block_x: int, block_z: int) -> Vector3i:
	return _nodes.find_nearest(Vector2i(block_x, block_z)).anchor

## May return the shared empty_chunk or stone_chunk: duplicate it before editing it.
func generate(chunk_position: Vector3i) -> ChunkData:
	var chunk_start: Vector3i = chunk_position * ChunkData.CHUNK_SIZE
	if chunk_start.y > HIGHEST_BLOCK:
		return empty_chunk
	if chunk_start.y + ChunkData.CHUNK_SIZE - 1 < LOWEST_NON_STONE:
		return stone_chunk

	var plant_spots: Dictionary[Vector3i, int] = {}
	var canvas: ChunkCanvas = _fill_columns(chunk_start, plant_spots)
	# Nodes first: they overwrite the terrain, and trees only write over air. Plants last, on
	# the spots trees and nodes left.
	var nodes: Array[NodePlacer.NodePlan] = _nodes.plan_near_chunk(chunk_start, TreePlacer.REACH + TreePlacer.NODE_CLEARANCE)
	var node_anchors: Array[Vector3i] = _nodes.place(canvas, chunk_start, nodes)
	_trees.place(canvas, chunk_start, nodes)
	_ground_plants.place(canvas, plant_spots)
	return canvas.to_chunk_data(node_anchors)

func _fill_columns(chunk_start: Vector3i, plant_spots: Dictionary[Vector3i, int]) -> ChunkCanvas:
	var blocks: PackedByteArray = PackedByteArray()
	var air_count: int = 0
	var data_range: Array = range(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE)
	for z: int in data_range:
		for x: int in data_range:
			var block_x: int = chunk_start.x + x
			var block_z: int = chunk_start.z + z
			var biome_value: float = _shape.get_biome_value(block_x, block_z)
			var surface_height: int = _shape.get_surface_height_at(biome_value, block_x, block_z)
			var biome: BiomeDefinition = _shape.get_biome_at(biome_value)
			blocks.append_array(biome.get_column(surface_height, chunk_start.y, block_x, block_z))

			var local_surface_y: int = surface_height - chunk_start.y
			if biome.ground_plant:
				_ground_plants.pick(biome, Vector3i(x, local_surface_y, z), block_x, block_z, plant_spots)
			var is_inner_column: bool = x == clampi(x, 0, ChunkData.CHUNK_SIZE - 1) and z == clampi(z, 0, ChunkData.CHUNK_SIZE - 1)
			if is_inner_column:
				air_count += ChunkData.CHUNK_SIZE - clampi(local_surface_y, 0, ChunkData.CHUNK_SIZE)
	return ChunkCanvas.new(blocks, air_count)
