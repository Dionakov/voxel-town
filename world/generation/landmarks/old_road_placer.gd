@tool
class_name OldRoadPlacer extends RefCounted
## Worn gravel roads between places people built, so finding one leads to the next. They stop at
## the water: the bridges are gone.

const GRAVEL: BlockType = preload("res://blocks/data/gravel.tres")
const HALF_WIDTH: float = 1.7
## How much of the road is left, from its middle to its edge.
const COVER_MIDDLE: float = 0.95
const COVER_EDGE: float = 0.5
## How far a road strays from the straight line, and over how many blocks.
const BEND: float = 14.0
const BEND_LENGTH: float = 90.0
## Each cell looks for a neighbor in these directions only, so no road is drawn twice.
const _NEIGHBOR_CELLS: Array[Vector2i] = [
	Vector2i(1, 0), Vector2i(0, 1), Vector2i(1, 1), Vector2i(-1, 1),
	Vector2i(2, 0), Vector2i(0, 2), Vector2i(2, 1), Vector2i(1, 2), Vector2i(-1, 2), Vector2i(-2, 1),
]
const MAX_LENGTH: float = 280.0
const _SALT: int = 0x40ad

class Road:
	var start: Vector2
	var direction: Vector2
	var length: float
	var bend_side: float
	## The road begins and ends outside the landmarks.
	var start_gap: float
	var end_gap: float

	func _init(from: LandmarkPlan, to: LandmarkPlan) -> void:
		start = Vector2(from.origin.x, from.origin.z)
		var offset: Vector2 = Vector2(to.origin.x, to.origin.z) - start
		length = offset.length()
		direction = offset / length
		bend_side = 1.0 if hash(Vector2i(start)) & 1 else -1.0
		start_gap = from.landmark.reach
		end_gap = to.landmark.reach

	## INF past its ends.
	func get_distance_from_middle(block: Vector2i) -> float:
		var offset: Vector2 = Vector2(block) - start
		var along: float = offset.dot(direction)
		if along < start_gap or along > length - end_gap:
			return INF
		# Both ends stay in place: the bend grows from 0 and shrinks back to 0.
		var bend: float = sin(along / BEND_LENGTH * TAU) * bend_side * BEND * sin(along / length * PI)
		return absf(offset.cross(direction) - bend)

	func is_near(point: Vector2, distance: float) -> bool:
		return Geometry2D.get_closest_point_to_segment(point, start, start + direction * length).distance_to(point) < distance

class CellRoads:
	var roads: Array[Road] = []

var _seed: int
var _landmarks: LandmarkPlacer
var _roads_around: PlanCache = PlanCache.new(64, _plan_roads_around)

func _init(noise_seed: int, landmarks: LandmarkPlacer) -> void:
	_seed = noise_seed
	_landmarks = landmarks

func add_roads_to(plan: ColumnPlan) -> void:
	var center: Vector2 = Vector2(plan.start) + Vector2.ONE * ChunkData.CHUNK_SIZE / 2.0
	var cell: Vector2i = Vector2i((center / LandmarkPlacer.CELL_SIZE).floor())
	var around: CellRoads = _roads_around.get_plan(cell)
	for road: Road in around.roads:
		if road.is_near(center, BEND + HALF_WIDTH + ChunkData.CHUNK_SIZE):
			plan.roads.append(road)
			_wear_ground(plan, road)

## Every road that may cross the cell.
func _plan_roads_around(cell: Vector2i) -> CellRoads:
	var around: CellRoads = CellRoads.new()
	for cell_z: int in range(cell.y - 2, cell.y + 3):
		for cell_x: int in range(cell.x - 2, cell.x + 3):
			_add_roads_from(Vector2i(cell_x, cell_z), around.roads)
	return around

func _add_roads_from(cell: Vector2i, roads: Array[Road]) -> void:
	var from: LandmarkPlan = _landmarks.get_site_or_null(cell)
	if from == null or not from.landmark.is_built_by_people:
		return
	for neighbor: Vector2i in _NEIGHBOR_CELLS:
		var to: LandmarkPlan = _landmarks.get_site_or_null(cell + neighbor)
		if to == null or not to.landmark.is_built_by_people:
			continue
		var road: Road = Road.new(from, to)
		if road.length <= MAX_LENGTH:
			roads.append(road)

func _wear_ground(plan: ColumnPlan, road: Road) -> void:
	for index: int in plan.heights.size():
		if plan.heights[index] <= Terrain.WATER_LEVEL + 1:
			continue
		var block: Vector2i = plan.to_block(index)
		var from_middle: float = road.get_distance_from_middle(block)
		if from_middle < HALF_WIDTH and _roll(block) < lerpf(COVER_MIDDLE, COVER_EDGE, from_middle / HALF_WIDTH):
			plan.road_columns[index] = true

static func is_on_road(block: Vector2i, roads: Array[Road]) -> bool:
	return roads.any(func(road: Road) -> bool: return road.get_distance_from_middle(block) < HALF_WIDTH)

func draw(canvas: ChunkCanvas, chunk_start_y: int, plan: ColumnPlan) -> void:
	for index: int in plan.road_columns:
		var local_y: int = plan.heights[index] - 1 - chunk_start_y
		if local_y != clampi(local_y, -ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE):
			continue
		var column: Vector2i = ColumnPlan.to_local(index)
		canvas.replace_rock(Vector3i(column.x, local_y, column.y), GRAVEL.get_id())

func _roll(block: Vector2i) -> float:
	return HashRandom.get_fraction(hash(Vector4i(block.x, block.y, _seed, _SALT)))
