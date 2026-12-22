@tool
class_name NodePlacer extends RefCounted
## Resource nodes (docs/design/resource_nodes.md, part E): at most one per CELL_SIZE² cell of
## columns, plus a starter set around the world center. A node depends on the seed and its cell
## only, so every chunk it touches draws the same node.

const CELL_SIZE: int = 48
const NODE_CHANCE: float = 0.35
## Nodes stay this far inside their cell, so two of them are at least 8 blocks apart.
const CELL_MARGIN: int = 4
## Each node draws this many spots and takes the first one that isn't steep.
const SPOT_COUNT: int = 4
## Where the ground rises more than this across the footprint, it buries part of the boulder.
const MAX_GROUND_RISE: int = 1

const STARTER_KINDS: Array[StringName] = [&"iron", &"copper", &"coal"]
## Blocks from the world center to the anchor. The design says 30 to 80: this leaves room for
## rounding and for the rest of the footprint.
const STARTER_MIN_DISTANCE: float = 32.0
const STARTER_MAX_DISTANCE: float = 78.0
const STARTER_ANGLE_JITTER: float = deg_to_rad(20.0)
## A cell's node closer than this to a starter is skipped.
const STARTER_CLEARANCE: float = 8.0

## Weights per ResourceNodeType.Purity, at the world center and from FAR_DISTANCE on; blended
## in between.
const NEAR_PURITY_WEIGHTS: PackedFloat32Array = [50.0, 40.0, 10.0]
const FAR_PURITY_WEIGHTS: PackedFloat32Array = [20.0, 45.0, 35.0]
const FAR_DISTANCE: float = 1000.0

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

	## True when at most this many blocks separate the column from the footprint, diagonals included.
	func is_column_within(column: Vector2i, distance: int) -> bool:
		var first: Vector2i = get_column() - Vector2i.ONE * distance
		var last: Vector2i = get_column() + Vector2i(NodeFootprint.SIZE.x - 1, NodeFootprint.SIZE.z - 1) + Vector2i.ONE * distance
		return column == column.clamp(first, last)

var _seed: int
var _shape: TerrainShape
## Kind -> block ids, indexed by purity.
var _block_ids_by_kind: Dictionary[StringName, PackedInt32Array] = {}
var _starters: Array[NodePlan] = []

func _init(noise_seed: int, shape: TerrainShape) -> void:
	_seed = noise_seed
	_shape = shape
	for type: BlockType in BlockRegistry.block_types:
		if type.resource_node == null:
			continue
		var block_ids: PackedInt32Array = _block_ids_by_kind.get(type.resource_node.kind, PackedInt32Array([0, 0, 0]))
		block_ids[type.resource_node.purity] = type.id
		_block_ids_by_kind[type.resource_node.kind] = block_ids
	_starters = _plan_starters()

func get_starters() -> Array[NodePlan]:
	return _starters

## Every node with a part at most margin blocks away from the chunk's columns.
func plan_near_chunk(chunk_start: Vector3i, margin: int) -> Array[NodePlan]:
	var first_column: Vector2i = Vector2i(chunk_start.x, chunk_start.z) - Vector2i.ONE * margin \
		- Vector2i(NodeFootprint.SIZE.x - 1, NodeFootprint.SIZE.z - 1)
	var last_column: Vector2i = Vector2i(chunk_start.x, chunk_start.z) + Vector2i.ONE * (ChunkData.CHUNK_SIZE - 1 + margin)
	var first_cell: Vector2i = _get_cell(first_column)
	var last_cell: Vector2i = _get_cell(last_column)
	var candidates: Array[NodePlan] = _starters.duplicate()
	for cell_z: int in range(first_cell.y, last_cell.y + 1):
		for cell_x: int in range(first_cell.x, last_cell.x + 1):
			var node: NodePlan = plan_cell(Vector2i(cell_x, cell_z))
			if node:
				candidates.append(node)
	return candidates.filter(func(node: NodePlan) -> bool:
		return node.get_column() == node.get_column().clamp(first_column, last_column))

## Draws the nodes over the terrain. Returns the anchors inside the chunk.
func place(canvas: ChunkCanvas, chunk_start: Vector3i, nodes: Array[NodePlan]) -> Array[Vector3i]:
	var anchors: Array[Vector3i] = []
	for node: NodePlan in nodes:
		var local_anchor: Vector3i = node.anchor - chunk_start
		if ChunkData.is_inside_chunk(local_anchor):
			anchors.append(local_anchor)
		for cell: Vector3i in NodeFootprint.get_cells(local_anchor):
			canvas.force_put(cell, node.block_id if cell == local_anchor else BlockRegistry.NODE_FILLER_ID)
	return anchors

## Null when the cell has no node.
func plan_cell(cell: Vector2i) -> NodePlan:
	var rng: RandomNumberGenerator = RandomNumberGenerator.new()
	rng.seed = hash(Vector4i(cell.x, cell.y, _seed, _CELL_SALT))
	# Changing the order or the number of these rolls moves the nodes of every existing world.
	var node_roll: float = rng.randf()
	var spots: Array[Vector2i] = []
	for spot_index: int in SPOT_COUNT:
		var offset_x: int = rng.randi_range(CELL_MARGIN, CELL_SIZE - 1 - CELL_MARGIN)
		var offset_z: int = rng.randi_range(CELL_MARGIN, CELL_SIZE - 1 - CELL_MARGIN)
		spots.append(cell * CELL_SIZE + Vector2i(offset_x, offset_z))
	var kind_roll: float = rng.randf()
	var purity_roll: float = rng.randf()
	if node_roll >= NODE_CHANCE:
		return null

	var column: Vector2i = pick_spot(spots, _shape.get_surface_height)
	for starter: NodePlan in _starters:
		if starter.get_column().distance_to(column) < STARTER_CLEARANCE:
			return null
	var kind_weights: Dictionary[StringName, int] = _shape.get_biome(column.x, column.y).node_weights
	if kind_weights.is_empty():
		return null
	var kind: StringName = kind_weights.keys()[pick_weighted(PackedFloat32Array(kind_weights.values()), kind_roll)]
	var purity: int = pick_weighted(get_purity_weights(column.length()), purity_roll)
	return _build_plan(column, kind, purity)

## The nearest node to this column, starters included.
func find_nearest(column: Vector2i) -> NodePlan:
	var nearest: NodePlan = null
	var nearest_distance: float = INF
	for starter: NodePlan in _starters:
		if starter.get_column().distance_to(column) < nearest_distance:
			nearest = starter
			nearest_distance = starter.get_column().distance_to(column)
	var center_cell: Vector2i = _get_cell(column)
	var ring: int = 0
	# Everything in a ring is at least (ring - 1) whole cells away.
	while (ring - 1) * CELL_SIZE < nearest_distance:
		for cell_z: int in range(-ring, ring + 1):
			for cell_x: int in range(-ring, ring + 1):
				if maxi(absi(cell_x), absi(cell_z)) != ring:
					continue
				var node: NodePlan = plan_cell(center_cell + Vector2i(cell_x, cell_z))
				if node and node.get_column().distance_to(column) < nearest_distance:
					nearest = node
					nearest_distance = node.get_column().distance_to(column)
		ring += 1
	return nearest

## The first spot where the ground is flat enough, or the flattest one.
## get_surface_height(int, int) -> int.
static func pick_spot(spots: Array[Vector2i], get_surface_height: Callable) -> Vector2i:
	var flattest: Vector2i = spots[0]
	var smallest_rise: int = TerrainShape.MAX_HEIGHT
	for spot: Vector2i in spots:
		var heights: PackedInt32Array = _get_footprint_heights(spot, get_surface_height)
		heights.sort()
		var rise: int = heights[-1] - heights[0]
		if rise <= MAX_GROUND_RISE:
			return spot
		if rise < smallest_rise:
			flattest = spot
			smallest_rise = rise
	return flattest

## An index in weights. roll: 0..1.
static func pick_weighted(weights: PackedFloat32Array, roll: float) -> int:
	var total: float = 0.0
	for weight: float in weights:
		total += weight
	var remaining: float = roll * total
	for index: int in weights.size():
		remaining -= weights[index]
		if remaining < 0.0:
			return index
	return weights.size() - 1

static func get_purity_weights(distance_from_center: float) -> PackedFloat32Array:
	var blend: float = clampf(distance_from_center / FAR_DISTANCE, 0.0, 1.0)
	var weights: PackedFloat32Array = PackedFloat32Array()
	for purity: int in NEAR_PURITY_WEIGHTS.size():
		weights.append(lerpf(NEAR_PURITY_WEIGHTS[purity], FAR_PURITY_WEIGHTS[purity], blend))
	return weights

## One node per starter kind, a third of a turn apart around the world center.
func _plan_starters() -> Array[NodePlan]:
	var rng: RandomNumberGenerator = RandomNumberGenerator.new()
	rng.seed = hash(Vector2i(_seed, _STARTER_SALT))
	var starters: Array[NodePlan] = []
	var first_angle: float = rng.randf_range(0.0, TAU)
	for index: int in STARTER_KINDS.size():
		var middle_angle: float = first_angle + TAU * index / STARTER_KINDS.size()
		var spots: Array[Vector2i] = []
		for spot_index: int in SPOT_COUNT:
			var angle: float = middle_angle + rng.randf_range(-STARTER_ANGLE_JITTER, STARTER_ANGLE_JITTER)
			var distance: float = rng.randf_range(STARTER_MIN_DISTANCE, STARTER_MAX_DISTANCE)
			spots.append(Vector2i((Vector2.from_angle(angle) * distance).round()))
		var purity: int = ResourceNodeType.Purity.IMPURE if rng.randf() < 0.5 else ResourceNodeType.Purity.NORMAL
		starters.append(_build_plan(pick_spot(spots, _shape.get_surface_height), STARTER_KINDS[index], purity))
	return starters

## The anchor sits on the lowest of the footprint's columns, one block down: the bottom layer
## replaces the top ground blocks.
func _build_plan(column: Vector2i, kind: StringName, purity: int) -> NodePlan:
	var heights: PackedInt32Array = _get_footprint_heights(column, _shape.get_surface_height)
	heights.sort()
	return NodePlan.new(Vector3i(column.x, heights[0] - 1, column.y), _block_ids_by_kind[kind][purity])

static func _get_footprint_heights(column: Vector2i, get_surface_height: Callable) -> PackedInt32Array:
	var heights: PackedInt32Array = PackedInt32Array()
	for dz: int in NodeFootprint.SIZE.z:
		for dx: int in NodeFootprint.SIZE.x:
			heights.append(get_surface_height.call(column.x + dx, column.y + dz))
	return heights

static func _get_cell(column: Vector2i) -> Vector2i:
	return Vector2i((Vector2(column) / CELL_SIZE).floor())
