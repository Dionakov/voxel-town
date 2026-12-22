@tool
class_name TerrainGenerator extends RefCounted
## Builds a chunk's blocks: the biome columns, then the features drawn over them.

const MAX_COLUMN_PLANS: int = 64

static var empty_chunk: ChunkData = ChunkData.filled_with(BlockRegistry.AIR_ID)
static var stone_chunk: ChunkData = ChunkData.filled_with(BlockRegistry.STONE_ID)

var _shape: TerrainShape
var _nodes: NodePlacer
var _trees: TreePlacer
var _ground_plants: GroundPlantPlacer
var _plans: PlanCache = PlanCache.new(MAX_COLUMN_PLANS, _plan_column)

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

func find_nearest_node_anchor(block_x: int, block_z: int) -> Vector3i:
	return _nodes.find_nearest(Vector2i(block_x, block_z)).anchor

## May return the shared empty_chunk or stone_chunk: duplicate it before editing it.
func generate(chunk_position: Vector3i) -> ChunkData:
	var chunk_start: Vector3i = chunk_position * ChunkData.CHUNK_SIZE
	var plan: ColumnPlan = _plans.get_plan(Vector2i(chunk_start.x, chunk_start.z))
	var highest_block: int = plan.max_height + TreePlacer.MAX_HEIGHT
	if chunk_start.y > highest_block + ChunkData.PAD_SIZE:
		return empty_chunk
	if chunk_start.y + ChunkData.CHUNK_SIZE < _get_lowest_non_stone(plan):
		return stone_chunk

	var canvas: ChunkCanvas = _fill_columns(plan, chunk_start.y)
	# Nodes first: they overwrite the terrain, and trees only write over air. Plants last, on
	# the spots trees and nodes left.
	var node_anchors: Array[Vector3i] = _nodes.draw_and_get_anchors_in_chunk(canvas, chunk_start, plan.nodes)
	_trees.draw(canvas, chunk_start, plan.trees)
	_ground_plants.draw(canvas, chunk_start.y, plan)
	return canvas.to_chunk_data(node_anchors)

func _plan_column(column_start: Vector2i) -> ColumnPlan:
	var plan: ColumnPlan = ColumnPlan.new(column_start, _shape)
	plan.nodes = _nodes.plan_nodes_near_chunk(column_start, TreePlacer.REACH + TreePlacer.NODE_CLEARANCE)
	plan.trees = _trees.plan_trees_near_chunk(column_start, plan.nodes)
	plan.ground_plants = _ground_plants.plan_plants(plan)
	return plan

## The layers just under the surface and a node's bottom layer are something else than stone.
static func _get_lowest_non_stone(plan: ColumnPlan) -> int:
	var lowest: int = plan.lowest_non_stone
	for node: NodePlacer.NodePlan in plan.nodes:
		lowest = mini(lowest, node.anchor.y)
	return lowest

func _fill_columns(plan: ColumnPlan, chunk_start_y: int) -> ChunkCanvas:
	var blocks: PackedByteArray = PackedByteArray()
	var air_count: int = 0
	var index: int = -1
	var biome_id: int = -1
	var biome: BiomeDefinition
	for local_z: int in range(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE):
		var is_own_row: bool = local_z >= 0 and local_z < ChunkData.CHUNK_SIZE
		for local_x: int in range(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE):
			index += 1
			var surface_height: int = plan.heights[index]
			var block_x: int = plan.start.x + local_x
			var block_z: int = plan.start.y + local_z
			if plan.biome_ids[index] != biome_id:
				biome_id = plan.biome_ids[index]
				biome = BiomeRegistry.get_biome(biome_id)
			blocks.append_array(biome.get_column(surface_height, chunk_start_y, block_x, block_z))
			if is_own_row and local_x >= 0 and local_x < ChunkData.CHUNK_SIZE:
				air_count += ChunkData.CHUNK_SIZE - clampi(surface_height - chunk_start_y, 0, ChunkData.CHUNK_SIZE)
	return ChunkCanvas.new(blocks, air_count)
