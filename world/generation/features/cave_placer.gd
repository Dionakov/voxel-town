@tool
class_name CavePlacer extends RefCounted
## Tunnels that open on the surface, wind down and end in a chamber around a rich ore node, so
## every entrance leads somewhere. At most one cave per CELL_SIZE² cell.

const CELL_SIZE: int = 112
const CAVE_CHANCE: float = 0.55
const STEP_BLOCKS: float = 2.0
const MIN_STEPS: int = 24
const MAX_STEPS: int = 46
const MIN_RADIUS: float = 1.9
const MAX_RADIUS: float = 3.4
const CHAMBER_RADIUS: float = 7.5
## Half the caves fork: the second branch leaves the first partway and has its own chamber.
const FORK_CHANCE: float = 0.5
const FORK_STEPS: int = 20
## Vertical slope of the tunnel, in blocks per block: always walkable.
const GENTLEST_DESCENT: float = 0.15
const STEEPEST_DESCENT: float = 0.6
const MAX_TURN_PER_STEP: float = 0.22
const LOWEST_FLOOR: float = 10.0
const NODE_FLOOR_DEPTH: float = 3.0
## How far a cave can reach from its entrance: the longest tunnel, a fork and its chamber.
const MAX_REACH: int = int((MAX_STEPS + FORK_STEPS) * STEP_BLOCKS + CHAMBER_RADIUS) + 1
## Under a river, the roof is at least this thick.
const ROOF_UNDER_WATER: int = 4
const MIN_BLOCKS_TO_CENTER: float = 90.0

const _SALT: int = 0xcafe

class Bubble:
	var center: Vector3
	var radius: float
	## Nothing is dug below it.
	var floor_y: float

	func _init(bubble_center: Vector3, bubble_radius: float, bubble_floor_y: float) -> void:
		center = bubble_center
		radius = bubble_radius
		floor_y = bubble_floor_y

	func contains(block: Vector3i) -> bool:
		return block.y >= floor_y and (Vector3(block) + Vector3.ONE * 0.5).distance_squared_to(center) < radius * radius

class CavePlan extends RefCounted:
	var bubbles: Array[Bubble] = []
	var nodes: Array[NodePlacer.NodePlan] = []

var _seed: int
var _shape: TerrainShape
var _nodes: NodePlacer
var _plans: PlanCache = PlanCache.new(64, _plan_cell)

func _init(noise_seed: int, shape: TerrainShape, nodes: NodePlacer) -> void:
	_seed = noise_seed
	_shape = shape
	_nodes = nodes

## Fills the plan's caves: the bubbles that touch the chunk column, or the ground its trees need.
func add_caves_to(plan: ColumnPlan) -> void:
	var margin: int = TreePlacer.REACH + 1
	var area: Rect2 = Rect2(plan.start, Vector2.ONE * ChunkData.CHUNK_SIZE).grow(margin)
	var first_cell: Vector2i = Vector2i(((area.position - Vector2.ONE * MAX_REACH) / CELL_SIZE).floor())
	var last_cell: Vector2i = Vector2i(((area.end + Vector2.ONE * MAX_REACH) / CELL_SIZE).floor())
	for cell_z: int in range(first_cell.y, last_cell.y + 1):
		for cell_x: int in range(first_cell.x, last_cell.x + 1):
			var cave: CavePlan = _plans.get_plan(Vector2i(cell_x, cell_z))
			for bubble: Bubble in cave.bubbles:
				if area.grow(bubble.radius).has_point(Vector2(bubble.center.x, bubble.center.z)):
					plan.cave_bubbles.append(bubble)
			for node: NodePlacer.NodePlan in cave.nodes:
				if area.has_point(node.get_column()):
					plan.cave_nodes.append(node)

func dig(canvas: ChunkCanvas, chunk_start: Vector3i, plan: ColumnPlan) -> void:
	for bubble: Bubble in plan.cave_bubbles:
		_dig_bubble(canvas, chunk_start, bubble, plan)
	# Another tunnel may pass right under a chamber.
	for node: NodePlacer.NodePlan in plan.cave_nodes:
		for z: int in NodeFootprint.SIZE.z:
			for x: int in NodeFootprint.SIZE.x:
				canvas.put_over_air(node.anchor - chunk_start + Vector3i(x, -1, z), BlockRegistry.STONE_ID)

func get_cave(cell: Vector2i) -> CavePlan:
	return _plans.get_plan(cell)

static func is_dug(block: Vector3i, bubbles: Array[Bubble]) -> bool:
	return bubbles.any(func(bubble: Bubble) -> bool: return bubble.contains(block))

func _dig_bubble(canvas: ChunkCanvas, chunk_start: Vector3i, bubble: Bubble, plan: ColumnPlan) -> void:
	var local_center: Vector3 = bubble.center - Vector3(chunk_start) - Vector3.ONE * 0.5
	var first: Vector3i = Vector3i((local_center - Vector3.ONE * bubble.radius).ceil()).clampi(-ChunkData.PAD_SIZE, ChunkData.DATA_SIZE)
	var last: Vector3i = Vector3i((local_center + Vector3.ONE * bubble.radius).floor()).clampi(-ChunkData.PAD_SIZE - 1, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE - 1)
	var floor_y: int = ceili(bubble.floor_y) - chunk_start.y
	for z: int in range(first.z, last.z + 1):
		for x: int in range(first.x, last.x + 1):
			var horizontal_squared: float = Vector2(x - local_center.x, z - local_center.z).length_squared()
			if horizontal_squared >= bubble.radius * bubble.radius:
				continue
			var half_height: float = sqrt(bubble.radius * bubble.radius - horizontal_squared)
			var top_y: int = mini(last.y, ceili(local_center.y + half_height) - 1)
			var ground: int = plan.get_height(x, z)
			if ground <= Terrain.WATER_LEVEL + 1:
				top_y = mini(top_y, ground - ROOF_UNDER_WATER - chunk_start.y)
			var bottom_y: int = maxi(maxi(first.y, floor_y), floori(local_center.y - half_height) + 1)
			for y: int in range(bottom_y, top_y + 1):
				canvas.dig(Vector3i(x, y, z))

func _plan_cell(cell: Vector2i) -> CavePlan:
	var plan: CavePlan = CavePlan.new()
	var rng: RandomNumberGenerator = RandomNumberGenerator.new()
	rng.seed = hash(Vector4i(cell.x, cell.y, _seed, _SALT))
	if rng.randf() >= CAVE_CHANCE:
		return plan
	var entrance: Vector2i = cell * CELL_SIZE + Vector2i(rng.randi_range(0, CELL_SIZE - 1), rng.randi_range(0, CELL_SIZE - 1))
	var ground: int = _shape.get_surface_height(entrance.x, entrance.y)
	if ground <= Terrain.WATER_LEVEL + 1 or Vector2(entrance).length() < MIN_BLOCKS_TO_CENTER:
		return plan
	var heading: float = _pick_heading(entrance, rng)
	var start: Vector3 = Vector3(entrance.x, ground + 1.0, entrance.y)
	_add_tunnel(plan, rng, start, heading, rng.randi_range(MIN_STEPS, MAX_STEPS))
	if rng.randf() < FORK_CHANCE:
		@warning_ignore("integer_division")
		var fork: Bubble = plan.bubbles[plan.bubbles.size() / 2]
		_add_tunnel(plan, rng, fork.center, heading + (1.6 if rng.randf() < 0.5 else -1.6), FORK_STEPS)
	return plan

## Into the slope, so that the entrance is a doorway in a hillside rather than a pit. Any way on
## flat ground.
func _pick_heading(entrance: Vector2i, rng: RandomNumberGenerator) -> float:
	var uphill: Vector2 = Vector2(
		_shape.get_surface_height(entrance.x + 6, entrance.y) - _shape.get_surface_height(entrance.x - 6, entrance.y),
		_shape.get_surface_height(entrance.x, entrance.y + 6) - _shape.get_surface_height(entrance.x, entrance.y - 6))
	return uphill.angle() if uphill.length() > 1.0 else rng.randf_range(0.0, TAU)

func _add_tunnel(plan: CavePlan, rng: RandomNumberGenerator, start: Vector3, start_heading: float, step_count: int) -> void:
	var position: Vector3 = start
	var heading: float = start_heading
	var turn: float = 0.0
	var descent: float = rng.randf_range(GENTLEST_DESCENT, STEEPEST_DESCENT)
	for step: int in step_count:
		var radius: float = rng.randf_range(MIN_RADIUS, MAX_RADIUS)
		plan.bubbles.append(Bubble.new(position, radius, position.y - MIN_RADIUS))
		turn = clampf(turn + rng.randf_range(-0.1, 0.1), -MAX_TURN_PER_STEP, MAX_TURN_PER_STEP)
		heading += turn
		descent = clampf(descent + rng.randf_range(-0.12, 0.12), GENTLEST_DESCENT, STEEPEST_DESCENT)
		if position.y < LOWEST_FLOOR + CHAMBER_RADIUS:
			descent = 0.0
		position += Vector3(cos(heading), -descent, sin(heading)) * STEP_BLOCKS
	_add_chamber(plan, rng, position)

func _add_chamber(plan: CavePlan, rng: RandomNumberGenerator, center: Vector3) -> void:
	var floor_y: float = floorf(center.y - NODE_FLOOR_DEPTH)
	plan.bubbles.append(Bubble.new(center, CHAMBER_RADIUS, floor_y))
	var anchor: Vector3i = Vector3i(roundi(center.x), int(floor_y) - 1, roundi(center.z))
	plan.nodes.append(_nodes.plan_cave_node(anchor, rng))
