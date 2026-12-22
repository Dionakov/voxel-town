@tool
class_name TerrainGenerator extends RefCounted
## Builds a chunk's blocks: the biome columns, then the features drawn over them.

const MAX_COLUMN_PLANS: int = 64
const CLAY: BlockType = preload("res://blocks/data/clay.tres")
## The lower, the more clay under water.
const CLAY_NOISE_THRESHOLD: float = 0.3

const DEEP_STONE: BlockType = preload("res://blocks/data/dark_stone.tres")
## Below this layer of chunks everything is deep stone; the layer itself mixes both stones.
const DEEP_STONE_CHUNK_Y: int = 2

static var empty_chunk: ChunkData = ChunkData.filled_with(BlockRegistry.AIR_ID)
static var stone_chunk: ChunkData = ChunkData.filled_with(BlockRegistry.STONE_ID)
static var deep_stone_chunk: ChunkData = ChunkData.filled_with(DEEP_STONE.get_id())
static var mixed_stone_chunk: ChunkData = _mix_stones()

var _shape: TerrainShape
var _nodes: NodePlacer
var _caves: CavePlacer
var _landmarks: LandmarkPlacer
var _ground_patches: GroundPatchPlacer
var _old_roads: OldRoadPlacer
var _trees: TreePlacer
var _ground_plants: GroundPlantPlacer
var _forage: ForagePlacer
var _clay_noise: FastNoiseLite = FastNoiseLite.new()
var _plans: PlanCache = PlanCache.new(MAX_COLUMN_PLANS, _plan_column)

func _init(noise_seed: int) -> void:
	_shape = TerrainShape.new(noise_seed)
	_clay_noise.seed = noise_seed - 3
	_clay_noise.frequency = 0.05
	_nodes = NodePlacer.new(noise_seed, _shape)
	_caves = CavePlacer.new(noise_seed, _shape, _nodes)
	_landmarks = LandmarkPlacer.new(noise_seed, _shape, _nodes)
	_ground_patches = GroundPatchPlacer.new(noise_seed)
	_old_roads = OldRoadPlacer.new(noise_seed, _landmarks)
	_trees = TreePlacer.new(noise_seed, _shape)
	_ground_plants = GroundPlantPlacer.new(noise_seed)
	_forage = ForagePlacer.new(noise_seed, _shape)
	# Rebuilt here rather than once so the terrain lab picks up edited biomes. They don't
	# depend on the seed, so rebuilding them on the shared biomes is harmless.
	for biome: BiomeDefinition in BiomeRegistry.biomes:
		biome.build_column_templates()

func get_surface_height(block_x: int, block_z: int) -> int:
	return _shape.get_surface_height(block_x, block_z)

func get_biome(block_x: int, block_z: int) -> BiomeDefinition:
	return _shape.get_biome(block_x, block_z)

## The landmark that covers this column, if any.
func find_landmark_or_null(block_x: int, block_z: int) -> LandmarkPlan:
	return _landmarks.find_at(Vector2i(block_x, block_z))

func find_nearest_node_anchor(block_x: int, block_z: int) -> Vector3i:
	return _nodes.find_nearest(Vector2i(block_x, block_z)).anchor

## May return the shared empty_chunk or a chunk of stone: duplicate it before editing it.
func generate(chunk_position: Vector3i) -> ChunkData:
	var chunk_start: Vector3i = chunk_position * ChunkData.CHUNK_SIZE
	var plan: ColumnPlan = _plans.get_plan(Vector2i(chunk_start.x, chunk_start.z))
	var highest_block: int = maxi(maxi(plan.max_height, RiverCarver.WATER_LEVEL) + TreePlacer.MAX_HEIGHT, plan.highest_landmark_block)
	if chunk_start.y > highest_block + ChunkData.PAD_SIZE:
		return empty_chunk
	if chunk_start.y + ChunkData.CHUNK_SIZE < _get_lowest_non_stone(plan):
		return _get_solid_chunk(chunk_position.y)

	var canvas: ChunkCanvas
	if chunk_position.y <= DEEP_STONE_CHUNK_Y:
		canvas = ChunkCanvas.new(_get_solid_chunk(chunk_position.y).blocks.duplicate(), 0)
	else:
		canvas = _fill_columns(plan, chunk_start.y)
	# Nodes first: caves are dug around them, and trees only write over air. Plants last, on
	# the spots trees and nodes left.
	var node_anchors: Array[Vector3i] = _nodes.draw_and_get_anchors_in_chunk(canvas, chunk_start, plan.nodes)
	_caves.dig(canvas, chunk_start, plan)
	node_anchors.append_array(_nodes.draw_and_get_anchors_in_chunk(canvas, chunk_start, plan.cave_nodes))
	_caves.draw_pillars(canvas, chunk_start, plan)
	_caves.decorate_chambers(canvas, chunk_start, plan)
	_ground_patches.draw(canvas, chunk_start.y, plan)
	_old_roads.draw(canvas, chunk_start.y, plan)
	_landmarks.draw(canvas, chunk_start, plan)
	_trees.draw(canvas, chunk_start, plan.trees)
	_ground_plants.draw(canvas, chunk_start.y, plan)
	return canvas.to_chunk_data(node_anchors)

static func _get_solid_chunk(chunk_y: int) -> ChunkData:
	if chunk_y > DEEP_STONE_CHUNK_Y:
		return stone_chunk
	return mixed_stone_chunk if chunk_y == DEEP_STONE_CHUNK_Y else deep_stone_chunk

## The pattern repeats from chunk to chunk, so that the paddings agree. Deeper is darker.
static func _mix_stones() -> ChunkData:
	var chunk: ChunkData = ChunkData.filled_with(BlockRegistry.STONE_ID)
	for x: int in range(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE):
		for y: int in range(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE):
			for z: int in range(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE):
				var random: int = hash(Vector3i(posmod(x, ChunkData.CHUNK_SIZE), y, posmod(z, ChunkData.CHUNK_SIZE)))
				if (random & 0xFFFF) / 65536.0 >= (y + 1.0) / ChunkData.CHUNK_SIZE:
					chunk.blocks[ChunkData.coords_to_index(Vector3i(x, y, z))] = DEEP_STONE.get_id()
	return chunk

func _plan_column(column_start: Vector2i) -> ColumnPlan:
	var plan: ColumnPlan = ColumnPlan.new(column_start, _shape)
	plan.nodes = _nodes.plan_nodes_near_chunk(column_start, TreePlacer.REACH + TreePlacer.NODE_CLEARANCE)
	_caves.add_caves_to(plan)
	_landmarks.add_landmarks_to(plan)
	plan.ground_patches = _ground_patches.plan_patches(plan)
	_old_roads.add_roads_to(plan)
	plan.trees = _trees.plan_trees_near_chunk(column_start, plan.nodes, plan.cave_bubbles, plan.landmarks)
	plan.trees = plan.trees.filter(func(tree: TreePlacer.TreePlan) -> bool: return not OldRoadPlacer.is_on_road(Vector2i(tree.base.x, tree.base.z), plan.roads))
	plan.ground_plants = _ground_plants.plan_plants(plan)
	_forage.add_patches_to(plan)
	return plan

## The layers just under the surface, a node's bottom layer and caves are something else than stone.
static func _get_lowest_non_stone(plan: ColumnPlan) -> int:
	var lowest: int = plan.lowest_non_stone
	for node: NodePlacer.NodePlan in plan.nodes:
		lowest = mini(lowest, node.anchor.y)
	for node: NodePlacer.NodePlan in plan.cave_nodes:
		lowest = mini(lowest, node.anchor.y)
	for bubble: CavePlacer.Bubble in plan.cave_bubbles:
		lowest = mini(lowest, floori(bubble.center.y - bubble.radius - CavePlacer.LINING_THICKNESS))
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
			if surface_height <= RiverCarver.WATER_LEVEL:
				var is_clay: bool = not biome.is_frozen and _clay_noise.get_noise_2d(block_x, block_z) > CLAY_NOISE_THRESHOLD
				var bed_id: int = CLAY.get_id() if is_clay else biome.shore_block.id
				_add_water(blocks, index * ChunkData.DATA_SIZE, surface_height, chunk_start_y, bed_id, biome.is_frozen)
				surface_height = RiverCarver.WATER_LEVEL
			if is_own_row and local_x >= 0 and local_x < ChunkData.CHUNK_SIZE:
				air_count += ChunkData.CHUNK_SIZE - clampi(surface_height - chunk_start_y, 0, ChunkData.CHUNK_SIZE)
	return ChunkCanvas.new(blocks, air_count)

## column_first_index: where the column, padding included, starts in blocks.
static func _add_water(blocks: PackedByteArray, column_first_index: int, surface_height: int, chunk_start_y: int, bed_id: int, is_frozen: bool) -> void:
	var first_y: int = maxi(surface_height - 1, chunk_start_y - ChunkData.PAD_SIZE)
	var last_y: int = mini(RiverCarver.WATER_LEVEL - 1, chunk_start_y + ChunkData.CHUNK_SIZE)
	for y: int in range(first_y, last_y + 1):
		var block_id: int = BlockRegistry.WATER_ID
		if y < surface_height:
			block_id = bed_id
		elif is_frozen and y == RiverCarver.WATER_LEVEL - 1:
			block_id = BlockRegistry.ICE_ID
		blocks[column_first_index + y - chunk_start_y + ChunkData.PAD_SIZE] = block_id
