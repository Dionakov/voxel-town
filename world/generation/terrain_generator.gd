@tool
class_name TerrainGenerator extends RefCounted
## Builds a chunk's blocks: the biome columns, then the features drawn over them.

static var empty_chunk: ChunkData = ChunkData.filled_with(BlockRegistry.AIR_ID)
static var stone_chunk: ChunkData = ChunkData.filled_with(BlockRegistry.STONE_ID)

var _shape: TerrainShape
var _nodes: NodePlacer
var _trees: TreePlacer
var _ground_plants: GroundPlantPlacer
var _plans: ColumnPlanCache = ColumnPlanCache.new(_plan_column)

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
	if chunk_start.y > plan.max_height + ChunkData.PAD_SIZE + TreePlacer.MAX_HEIGHT:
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

## The layers just under the surface, and a node's bottom layer, are something else than stone.
static func _get_lowest_non_stone(plan: ColumnPlan) -> int:
	var lowest: int = plan.min_height - BiomeRegistry.max_layers_over_stone
	for node: NodePlacer.NodePlan in plan.nodes:
		lowest = mini(lowest, node.anchor.y)
	return lowest

func _fill_columns(plan: ColumnPlan, chunk_start_y: int) -> ChunkCanvas:
	var blocks: PackedByteArray = PackedByteArray()
	var air_count: int = 0
	for index: int in plan.heights.size():
		var surface_height: int = plan.heights[index]
		var block: Vector2i = plan.to_block(index)
		blocks.append_array(BiomeRegistry.get_biome(plan.biome_ids[index]).get_column(surface_height, chunk_start_y, block.x, block.y))
		if not ColumnPlan.is_padding(index):
			air_count += ChunkData.CHUNK_SIZE - clampi(surface_height - chunk_start_y, 0, ChunkData.CHUNK_SIZE)
	return ChunkCanvas.new(blocks, air_count)
