@tool
class_name NodePlacer extends RefCounted
## Placement rules: docs/design/resource_nodes.md, part E.

const CELL_SIZE: int = 48
const NODE_CHANCE: float = 0.35
const MIN_BLOCKS_TO_CELL_EDGE: int = 4
const SPOTS_TRIED_PER_NODE: int = 4
const MAX_FOOTPRINT_GROUND_RISE: int = 1

const STARTER_KINDS: Array[StringName] = [&"iron", &"copper", &"coal"]
## The design says 30 to 80: this leaves room for rounding and for the rest of the footprint.
const STARTER_MIN_BLOCKS_FROM_CENTER: float = 32.0
const STARTER_MAX_BLOCKS_FROM_CENTER: float = 78.0
const STARTER_LAYOUTS_TRIED: int = 60
const STARTER_ANGLE_JITTER: float = deg_to_rad(20.0)
const MIN_BLOCKS_TO_STARTER: float = 8.0

const CENTER_WEIGHT_BY_PURITY: PackedFloat32Array = [50.0, 40.0, 10.0]
const FAR_WEIGHT_BY_PURITY: PackedFloat32Array = [20.0, 45.0, 35.0]
const FAR_BLOCKS_FROM_CENTER: float = 1000.0

## A cave has a node found nowhere else, rather than a rich one of the common ores.
const CAVE_ONLY_KIND_CHANCE: float = 0.4
const CAVE_PURE_CHANCE_AT_TOP: float = 0.3
const CAVE_PURE_CHANCE_AT_BOTTOM: float = 1.0
const CAVE_TOP_Y: float = 64.0
const CAVE_BOTTOM_Y: float = 20.0

const _CELL_SALT: int = 0x0de5
const _STARTER_SALT: int = 0x57a7

class NodePlan:
	var anchor: Vector3i
	var block_id: int

	func _init(node_anchor: Vector3i, node_block_id: int) -> void:
		anchor = node_anchor
		block_id = node_block_id

	func get_column() -> Vector2i:
		return Vector2i(anchor.x, anchor.z)

	func is_footprint_within(max_blocks: int, column: Vector2i) -> bool:
		var first: Vector2i = get_column() - Vector2i.ONE * max_blocks
		var last: Vector2i = get_column() + Vector2i(NodeFootprint.SIZE.x - 1, NodeFootprint.SIZE.z - 1) + Vector2i.ONE * max_blocks
		return column == column.clamp(first, last)

var _seed: int
var _shape: TerrainShape
var _block_ids_by_kind_and_purity: Dictionary[StringName, PackedInt32Array] = {}
var _surface_kinds: Array[StringName] = []
var _cave_kinds: Array[StringName] = []
var _starters: Array[NodePlan] = []

func _init(noise_seed: int, shape: TerrainShape) -> void:
	_seed = noise_seed
	_shape = shape
	for type: BlockType in BlockRegistry.block_types:
		if type.resource_node == null:
			continue
		var block_ids: PackedInt32Array = _block_ids_by_kind_and_purity.get(type.resource_node.kind, PackedInt32Array([0, 0, 0]))
		block_ids[type.resource_node.purity] = type.id
		_block_ids_by_kind_and_purity[type.resource_node.kind] = block_ids
		var kinds: Array[StringName] = _cave_kinds if type.resource_node.is_cave_only else _surface_kinds
		if not kinds.has(type.resource_node.kind):
			kinds.append(type.resource_node.kind)
	_starters = _plan_starters_around_center()

func get_starters() -> Array[NodePlan]:
	return _starters

func plan_nodes_near_chunk(chunk_corner: Vector2i, max_blocks_away: int) -> Array[NodePlan]:
	var first_column: Vector2i = chunk_corner - Vector2i.ONE * max_blocks_away \
		- Vector2i(NodeFootprint.SIZE.x - 1, NodeFootprint.SIZE.z - 1)
	var last_column: Vector2i = chunk_corner + Vector2i.ONE * (ChunkData.CHUNK_SIZE - 1 + max_blocks_away)
	var first_cell: Vector2i = _get_cell(first_column)
	var last_cell: Vector2i = _get_cell(last_column)
	var candidates: Array[NodePlan] = _starters.duplicate()
	for cell_z: int in range(first_cell.y, last_cell.y + 1):
		for cell_x: int in range(first_cell.x, last_cell.x + 1):
			var node: NodePlan = plan_node_or_null(Vector2i(cell_x, cell_z))
			if node:
				candidates.append(node)
	return candidates.filter(func(node: NodePlan) -> bool:
		return node.get_column() == node.get_column().clamp(first_column, last_column))

func draw_and_get_anchors_in_chunk(canvas: ChunkCanvas, chunk_start: Vector3i, nodes: Array[NodePlan]) -> Array[Vector3i]:
	var local_anchors: Array[Vector3i] = []
	for node: NodePlan in nodes:
		var local_anchor: Vector3i = node.anchor - chunk_start
		if ChunkData.is_inside_chunk(local_anchor):
			local_anchors.append(local_anchor)
		for cell: Vector3i in NodeFootprint.get_cells(local_anchor):
			canvas.force_put(cell, node.block_id if cell == local_anchor else BlockRegistry.NODE_FILLER_ID)
	return local_anchors

## Richer than on the surface: never impure, and the deeper the better.
func plan_cave_node(anchor: Vector3i, rng: RandomNumberGenerator) -> NodePlan:
	var kinds: Array[StringName] = _cave_kinds if rng.randf() < CAVE_ONLY_KIND_CHANCE else _surface_kinds
	var kind: StringName = kinds[rng.randi_range(0, kinds.size() - 1)]
	var depth: float = clampf(inverse_lerp(CAVE_TOP_Y, CAVE_BOTTOM_Y, anchor.y), 0.0, 1.0)
	var pure_chance: float = lerpf(CAVE_PURE_CHANCE_AT_TOP, CAVE_PURE_CHANCE_AT_BOTTOM, depth)
	var purity: int = ResourceNodeType.Purity.PURE if rng.randf() < pure_chance else ResourceNodeType.Purity.NORMAL
	return NodePlan.new(anchor, _block_ids_by_kind_and_purity[kind][purity])

func plan_node_or_null(cell: Vector2i) -> NodePlan:
	var rng: RandomNumberGenerator = RandomNumberGenerator.new()
	rng.seed = hash(Vector4i(cell.x, cell.y, _seed, _CELL_SALT))
	# Changing the order or the number of these rolls moves the nodes of every existing world.
	var node_roll: float = rng.randf()
	var spots: Array[Vector2i] = []
	for spot_index: int in SPOTS_TRIED_PER_NODE:
		var offset_x: int = rng.randi_range(MIN_BLOCKS_TO_CELL_EDGE, CELL_SIZE - 1 - MIN_BLOCKS_TO_CELL_EDGE)
		var offset_z: int = rng.randi_range(MIN_BLOCKS_TO_CELL_EDGE, CELL_SIZE - 1 - MIN_BLOCKS_TO_CELL_EDGE)
		spots.append(cell * CELL_SIZE + Vector2i(offset_x, offset_z))
	var kind_roll: float = rng.randf()
	var purity_roll: float = rng.randf()
	if node_roll >= NODE_CHANCE:
		return null

	var column: Vector2i = pick_first_flat_or_flattest_spot(spots, _shape.get_surface_height)
	for starter: NodePlan in _starters:
		if starter.get_column().distance_to(column) < MIN_BLOCKS_TO_STARTER:
			return null
	var weight_by_kind: Dictionary[StringName, int] = _shape.get_biome(column.x, column.y).weight_by_node_kind
	if weight_by_kind.is_empty():
		return null
	var kind: StringName = weight_by_kind.keys()[pick_weighted_index(PackedFloat32Array(weight_by_kind.values()), kind_roll)]
	var purity: int = pick_weighted_index(get_weight_by_purity(column.length()), purity_roll)
	return _build_plan(column, kind, purity)

func find_nearest(column: Vector2i) -> NodePlan:
	var nearest: NodePlan = null
	var nearest_distance: float = INF
	for starter: NodePlan in _starters:
		if starter.get_column().distance_to(column) < nearest_distance:
			nearest = starter
			nearest_distance = starter.get_column().distance_to(column)
	var center_cell: Vector2i = _get_cell(column)
	var ring: int = 0
	while _get_min_distance_to_ring(ring) < nearest_distance:
		for cell_z: int in range(-ring, ring + 1):
			for cell_x: int in range(-ring, ring + 1):
				if maxi(absi(cell_x), absi(cell_z)) != ring:
					continue
				var node: NodePlan = plan_node_or_null(center_cell + Vector2i(cell_x, cell_z))
				if node and node.get_column().distance_to(column) < nearest_distance:
					nearest = node
					nearest_distance = node.get_column().distance_to(column)
		ring += 1
	return nearest

## Water counts as the steepest ground.
static func pick_first_flat_or_flattest_spot(spots: Array[Vector2i], get_surface_height: Callable) -> Vector2i:
	var flattest: Vector2i = spots[0]
	var smallest_rise: int = 2 * TerrainShape.MAX_HEIGHT
	for spot: Vector2i in spots:
		var heights: PackedInt32Array = _get_footprint_heights(spot, get_surface_height)
		heights.sort()
		var rise: int = heights[-1] - heights[0]
		if heights[0] <= RiverCarver.WATER_LEVEL:
			rise += TerrainShape.MAX_HEIGHT
		if rise <= MAX_FOOTPRINT_GROUND_RISE:
			return spot
		if rise < smallest_rise:
			flattest = spot
			smallest_rise = rise
	return flattest

static func pick_weighted_index(weights: PackedFloat32Array, roll_0_to_1: float) -> int:
	var total: float = 0.0
	for weight: float in weights:
		total += weight
	var remaining: float = roll_0_to_1 * total
	for index: int in weights.size():
		remaining -= weights[index]
		if remaining < 0.0:
			return index
	return weights.size() - 1

static func get_weight_by_purity(distance_from_center: float) -> PackedFloat32Array:
	var blend: float = clampf(distance_from_center / FAR_BLOCKS_FROM_CENTER, 0.0, 1.0)
	var weights: PackedFloat32Array = PackedFloat32Array()
	for purity: int in CENTER_WEIGHT_BY_PURITY.size():
		weights.append(lerpf(CENTER_WEIGHT_BY_PURITY[purity], FAR_WEIGHT_BY_PURITY[purity], blend))
	return weights

func _plan_starters_around_center() -> Array[NodePlan]:
	var rng: RandomNumberGenerator = RandomNumberGenerator.new()
	rng.seed = hash(Vector2i(_seed, _STARTER_SALT))
	var starters: Array[NodePlan] = []
	for layout_index: int in STARTER_LAYOUTS_TRIED:
		starters = _plan_starter_layout(rng)
		if starters.all(func(starter: NodePlan) -> bool: return starter.anchor.y >= RiverCarver.WATER_LEVEL - 1):
			break
	return starters

func _plan_starter_layout(rng: RandomNumberGenerator) -> Array[NodePlan]:
	var starters: Array[NodePlan] = []
	var angle_between_starters: float = TAU / STARTER_KINDS.size()
	var first_angle: float = rng.randf_range(0.0, TAU)
	for index: int in STARTER_KINDS.size():
		var middle_angle: float = first_angle + angle_between_starters * index
		var spots: Array[Vector2i] = []
		for spot_index: int in SPOTS_TRIED_PER_NODE:
			var angle: float = middle_angle + rng.randf_range(-STARTER_ANGLE_JITTER, STARTER_ANGLE_JITTER)
			var distance: float = rng.randf_range(STARTER_MIN_BLOCKS_FROM_CENTER, STARTER_MAX_BLOCKS_FROM_CENTER)
			spots.append(Vector2i((Vector2.from_angle(angle) * distance).round()))
		var purity: int = ResourceNodeType.Purity.IMPURE if rng.randf() < 0.5 else ResourceNodeType.Purity.NORMAL
		starters.append(_build_plan(pick_first_flat_or_flattest_spot(spots, _shape.get_surface_height), STARTER_KINDS[index], purity))
	return starters

func _build_plan(column: Vector2i, kind: StringName, purity: int) -> NodePlan:
	var heights: PackedInt32Array = _get_footprint_heights(column, _shape.get_surface_height)
	heights.sort()
	var lowest_ground_block_y: int = heights[0] - 1
	return NodePlan.new(Vector3i(column.x, lowest_ground_block_y, column.y), _block_ids_by_kind_and_purity[kind][purity])

static func _get_footprint_heights(column: Vector2i, get_surface_height: Callable) -> PackedInt32Array:
	var heights: PackedInt32Array = PackedInt32Array()
	for dz: int in NodeFootprint.SIZE.z:
		for dx: int in NodeFootprint.SIZE.x:
			heights.append(get_surface_height.call(column.x + dx, column.y + dz))
	return heights

static func _get_min_distance_to_ring(ring: int) -> int:
	var whole_cells_between: int = maxi(ring - 1, 0)
	return whole_cells_between * CELL_SIZE

static func _get_cell(column: Vector2i) -> Vector2i:
	return Vector2i((Vector2(column) / CELL_SIZE).floor())
