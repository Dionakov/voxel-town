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
const MAX_REACH: int = int((MAX_STEPS + FORK_STEPS) * STEP_BLOCKS + CAVERN_RADIUS * 3.0) + 1
## Under a river, the roof is at least this thick.
const ROOF_UNDER_WATER: int = 4
const MIN_BLOCKS_TO_CENTER: float = 90.0
## Themes in warm and mild places, all equally likely. Frozen ones are always lined with ice.
const THEMES: Array[ChamberTheme] = [
	preload("res://world/generation/features/chambers/mushrooms.tres"),
	preload("res://world/generation/features/chambers/pool.tres"),
	preload("res://world/generation/features/chambers/dark.tres"),
	preload("res://world/generation/features/chambers/dark_pool.tres"),
	preload("res://world/generation/features/chambers/crystal.tres"),
]
const FROZEN_THEME: ChamberTheme = preload("res://world/generation/features/chambers/ice.tres")
## Under volcanic land.
const VOLCANIC_THEME: ChamberTheme = preload("res://world/generation/features/chambers/magma.tres")
const VOLCANIC_BIOME: String = "Volcanic land"
## A great cavern takes the place of the chamber at the end of the longest tunnels.
const CAVERN_CHANCE: float = 0.4
const CAVERN_MAX_FLOOR_Y: float = 38.0
const CAVERN_RADIUS: float = 12.0
const CAVERN_BUBBLES: int = 4
const CAVERN_FLOOR_DEPTH: float = 5.0
const CAVERN_NODES: int = 3
const PILLAR_CELL_SIZE: int = 7
const PILLAR_CHANCE: float = 0.75
const PILLAR_WAIST: float = 0.9
const BROKEN_PILLAR_WAIST: float = -0.9
const PILLAR_WIDENING: float = 2.4
const MIN_BLOCKS_PILLAR_TO_NODE: int = 2
## Where a broken pillar is thinner than this, it glows.
const TIP_RADIUS: float = 0.5
const TIP_BLOCK: BlockType = preload("res://blocks/data/glow_crystal.tres")
const LINING_THICKNESS: float = 1.5
## The last bubbles of a tunnel get the lining of its chamber: a hint of what comes.
const LINED_TUNNEL_BUBBLES: int = 7
const POOL_INNER_RADIUS: float = 2.6
const POOL_OUTER_RADIUS: float = 5.5

const _SALT: int = 0xcafe

class Bubble:
	var center: Vector3
	var radius: float
	## Nothing is dug below it.
	var floor_y: float
	## Null for plain tunnels.
	var theme: ChamberTheme
	var is_chamber: bool = false
	## Its floor has a lake, and pillars of rock hold up its roof.
	var is_cavern: bool = false

	func _init(bubble_center: Vector3, bubble_radius: float, bubble_floor_y: float) -> void:
		center = bubble_center
		radius = bubble_radius
		floor_y = bubble_floor_y

	func contains(block: Vector3i) -> bool:
		return block.y >= floor_y and (Vector3(block) + Vector3.ONE * 0.5).distance_squared_to(center) < radius * radius

## Wider towards the floor and the roof. A broken one has a gap in the middle.
class Pillar:
	var middle: Vector2i
	var is_broken: bool

	## up: 0 at the floor of the cavern, 1 at its roof.
	func get_radius(up: float) -> float:
		var from_waist: float = absf(up * 2.0 - 1.0)
		return (BROKEN_PILLAR_WAIST if is_broken else PILLAR_WAIST) + PILLAR_WIDENING * from_waist * from_waist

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
		if bubble.theme and bubble.theme.lining:
			_line_bubble(canvas, chunk_start, bubble)
	for bubble: Bubble in plan.cave_bubbles:
		_dig_bubble(canvas, chunk_start, bubble, plan)
	# Another tunnel may pass right under a chamber.
	for node: NodePlacer.NodePlan in plan.cave_nodes:
		for z: int in NodeFootprint.SIZE.z:
			for x: int in NodeFootprint.SIZE.x:
				canvas.put_over_air(node.anchor - chunk_start + Vector3i(x, -1, z), BlockRegistry.STONE_ID)

func get_cave(cell: Vector2i) -> CavePlan:
	return _plans.get_plan(cell)

## After the nodes: pillars go around them.
func draw_pillars(canvas: ChunkCanvas, chunk_start: Vector3i, plan: ColumnPlan) -> void:
	for bubble: Bubble in plan.cave_bubbles:
		if not bubble.is_cavern or not _is_at_height_of_chunk(bubble, chunk_start.y):
			continue
		for index: int in plan.heights.size():
			var column: Vector2i = plan.to_block(index)
			if Vector2(column).distance_to(Vector2(bubble.center.x, bubble.center.z)) >= bubble.radius:
				continue
			var pillar: Pillar = _get_pillar_or_null(column, plan.cave_nodes)
			if pillar:
				_draw_pillar_column(canvas, chunk_start, bubble, pillar, column)

static func _is_at_height_of_chunk(bubble: Bubble, chunk_start_y: int) -> bool:
	return bubble.floor_y - 1.0 <= chunk_start_y + ChunkData.CHUNK_SIZE and bubble.center.y + bubble.radius >= chunk_start_y - ChunkData.PAD_SIZE - 1.0

## The blocks of the pillar in one column of the chunk.
static func _draw_pillar_column(canvas: ChunkCanvas, chunk_start: Vector3i, cavern: Bubble, pillar: Pillar, column: Vector2i) -> void:
	var floor_y: int = int(cavern.floor_y) - 1
	var roof_y: int = ceili(cavern.center.y + cavern.radius)
	var first_y: int = maxi(floor_y, chunk_start.y - ChunkData.PAD_SIZE)
	var last_y: int = mini(roof_y, chunk_start.y + ChunkData.CHUNK_SIZE)
	var rock_id: int = cavern.theme.lining.id if cavern.theme.lining else BlockRegistry.STONE_ID
	var from_middle: float = Vector2(column - pillar.middle).length()
	for y: int in range(first_y, last_y + 1):
		var radius: float = pillar.get_radius(inverse_lerp(floor_y, roof_y, y))
		if from_middle <= radius:
			var is_tip: bool = pillar.is_broken and radius < TIP_RADIUS
			canvas.put_over_air(Vector3i(column.x, y, column.y) - chunk_start, TIP_BLOCK.get_id() if is_tip else rock_id)

func _get_pillar_or_null(column: Vector2i, nodes: Array[NodePlacer.NodePlan]) -> Pillar:
	var cell: Vector2i = Vector2i((Vector2(column) / PILLAR_CELL_SIZE).floor())
	var random: int = hash(Vector4i(cell.x, cell.y, _seed, _SALT + 1))
	if HashRandom.get_byte_fraction(random, 0) >= PILLAR_CHANCE:
		return null
	var pillar: Pillar = Pillar.new()
	# Shifting the hash drops the bits already used, for a new random number each time.
	# The middle is off the edges of the cell, so that a pillar never leaves it.
	pillar.middle = cell * PILLAR_CELL_SIZE + Vector2i(2 + (random >> 8) % 3, 2 + (random >> 16) % 3)
	pillar.is_broken = (random >> 24) % 3 > 0
	if nodes.any(func(node: NodePlacer.NodePlan) -> bool: return node.is_footprint_within(MIN_BLOCKS_PILLAR_TO_NODE, pillar.middle)):
		return null
	return pillar

static func _is_lake(block: Vector2i) -> bool:
	return sin(block.x * 0.21) + sin(block.y * 0.24) + sin((block.x + block.y) * 0.13) > 0.9

static func _fill_lake(canvas: ChunkCanvas, ground: Vector3i, block_id: int) -> void:
	if canvas.get_block(ground + Vector3i.UP) == BlockRegistry.AIR_ID and BlockRegistry.is_opaque(canvas.get_block(ground)):
		canvas.force_put(ground, block_id)

## After the nodes: decor goes where they left room.
func decorate_chambers(canvas: ChunkCanvas, chunk_start: Vector3i, plan: ColumnPlan) -> void:
	for bubble: Bubble in plan.cave_bubbles:
		var floor_y: int = ceili(bubble.floor_y) - chunk_start.y
		if not bubble.is_chamber or floor_y - 1 < -ChunkData.PAD_SIZE or floor_y > ChunkData.CHUNK_SIZE:
			continue
		for index: int in plan.heights.size():
			var local: Vector2i = ColumnPlan.to_local(index)
			var block: Vector2i = plan.to_block(index)
			var from_center: float = Vector2(block.x + 0.5, block.y + 0.5).distance_to(Vector2(bubble.center.x, bubble.center.z))
			if from_center >= bubble.radius:
				continue
			if bubble.is_cavern and _is_lake(block):
				_fill_lake(canvas, Vector3i(local.x, floor_y - 1, local.y), bubble.theme.pool_block.id)
			else:
				_decorate_floor(canvas, Vector3i(local.x, floor_y, local.y), bubble.theme, from_center, hash(Vector4i(block.x, block.y, _seed, _SALT)))

static func _decorate_floor(canvas: ChunkCanvas, on_floor: Vector3i, theme: ChamberTheme, from_center: float, random: int) -> void:
	var ground: Vector3i = on_floor + Vector3i.DOWN
	if canvas.get_block(on_floor) != BlockRegistry.AIR_ID or not BlockRegistry.is_opaque(canvas.get_block(ground)):
		return
	if theme.has_pool and from_center > POOL_INNER_RADIUS and from_center < POOL_OUTER_RADIUS:
		canvas.force_put(ground, theme.pool_block.id)
		return
	var roll: float = HashRandom.get_fraction(random)
	for plant: BlockType in theme.floor_plants:
		roll -= theme.floor_plants[plant]
		if roll < 0.0:
			canvas.put_over_air(on_floor, plant.id)
			return

static func is_dug(block: Vector3i, bubbles: Array[Bubble]) -> bool:
	return bubbles.any(func(bubble: Bubble) -> bool: return bubble.contains(block))

func _line_bubble(canvas: ChunkCanvas, chunk_start: Vector3i, bubble: Bubble) -> void:
	var outer_radius: float = bubble.radius + LINING_THICKNESS
	var local_center: Vector3 = bubble.center - Vector3(chunk_start) - Vector3.ONE * 0.5
	var first: Vector3i = Vector3i((local_center - Vector3.ONE * outer_radius).ceil()).clampi(-ChunkData.PAD_SIZE, ChunkData.DATA_SIZE)
	var last: Vector3i = Vector3i((local_center + Vector3.ONE * outer_radius).floor()).clampi(-ChunkData.PAD_SIZE - 1, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE - 1)
	for z: int in range(first.z, last.z + 1):
		for x: int in range(first.x, last.x + 1):
			for y: int in range(first.y, last.y + 1):
				if Vector3(x, y, z).distance_squared_to(local_center) < outer_radius * outer_radius:
					var is_gem: bool = bubble.theme.gem and _roll_block(chunk_start + Vector3i(x, y, z)) < bubble.theme.gem_chance
					canvas.replace_rock(Vector3i(x, y, z), bubble.theme.gem.id if is_gem else bubble.theme.lining.id)

func _roll_block(block: Vector3i) -> float:
	return HashRandom.get_fraction(hash(Vector4i(block.x, block.y, block.z, _seed)))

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
	if position.y - CAVERN_FLOOR_DEPTH < CAVERN_MAX_FLOOR_Y and rng.randf() < CAVERN_CHANCE:
		_add_cavern(plan, rng, position, heading)
	else:
		_add_chamber(plan, rng, position)

## Overlapping bubbles in a row, with one flat floor.
func _add_cavern(plan: CavePlan, rng: RandomNumberGenerator, entrance: Vector3, start_heading: float) -> void:
	var floor_y: float = maxf(floorf(entrance.y - CAVERN_FLOOR_DEPTH), LOWEST_FLOOR - 2.0)
	var theme: ChamberTheme = _pick_theme(_shape.get_biome(roundi(entrance.x), roundi(entrance.z)), rng)
	var heading: float = start_heading
	var center: Vector3 = Vector3(entrance.x, floor_y + CAVERN_FLOOR_DEPTH, entrance.z)
	for index: int in CAVERN_BUBBLES:
		var cavern: Bubble = Bubble.new(center, CAVERN_RADIUS * rng.randf_range(0.8, 1.0), floor_y)
		cavern.is_chamber = true
		cavern.is_cavern = true
		cavern.theme = theme
		plan.bubbles.append(cavern)
		if index < CAVERN_NODES:
			var side: Vector2 = Vector2.from_angle(heading + PI / 2.0) * 5.0 * (1.0 if index % 2 == 0 else -1.0)
			plan.nodes.append(_nodes.plan_cave_node(Vector3i(roundi(center.x + side.x), int(floor_y) - 1, roundi(center.z + side.y)), rng))
		heading += rng.randf_range(-0.7, 0.7)
		center += Vector3(cos(heading), 0.0, sin(heading)) * CAVERN_RADIUS * 0.6

func _add_chamber(plan: CavePlan, rng: RandomNumberGenerator, center: Vector3) -> void:
	var floor_y: float = floorf(center.y - NODE_FLOOR_DEPTH)
	var chamber: Bubble = Bubble.new(center, CHAMBER_RADIUS, floor_y)
	chamber.is_chamber = true
	chamber.theme = _pick_theme(_shape.get_biome(roundi(center.x), roundi(center.z)), rng)
	for bubble: Bubble in plan.bubbles.slice(-LINED_TUNNEL_BUBBLES):
		if not bubble.is_chamber:
			bubble.theme = chamber.theme
	plan.bubbles.append(chamber)
	var anchor: Vector3i = Vector3i(roundi(center.x), int(floor_y) - 1, roundi(center.z))
	plan.nodes.append(_nodes.plan_cave_node(anchor, rng))

static func _pick_theme(biome: BiomeDefinition, rng: RandomNumberGenerator) -> ChamberTheme:
	var theme: ChamberTheme = THEMES[rng.randi_range(0, THEMES.size() - 1)]
	if biome.is_frozen:
		return FROZEN_THEME
	return VOLCANIC_THEME if biome.name == VOLCANIC_BIOME else theme
