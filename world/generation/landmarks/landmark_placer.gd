@tool
class_name LandmarkPlacer extends RefCounted
## At most one landmark per CELL_SIZE² cell, on ground flat enough for it.

const CELL_SIZE: int = 144
const LANDMARK_CHANCE: float = 0.7
const SPOTS_TRIED: int = 6
## Cells whose landmark must be on a river. They get more tries, because rivers are narrow.
const RIVER_CELL_SHARE: float = 0.25
const RIVER_SPOTS_TRIED: int = 24
const MAX_REACH: int = 24
const MIN_BLOCKS_TO_CENTER: float = 70.0
const _SALT: int = 0x1a4d

var _seed: int
var _shape: TerrainShape
var _nodes: NodePlacer
## Where each landmark stands, without its blocks: cheap, for whoever needs many cells.
var _sites: PlanCache = PlanCache.new(512, _plan_site)
var _plans: PlanCache = PlanCache.new(64, _plan_landmark)

func _init(noise_seed: int, shape: TerrainShape, nodes: NodePlacer) -> void:
	_seed = noise_seed
	_shape = shape
	_nodes = nodes

func add_landmarks_to(plan: ColumnPlan) -> void:
	var margin: int = MAX_REACH + TreePlacer.REACH
	var first_cell: Vector2i = Vector2i((Vector2(plan.start - Vector2i.ONE * margin) / CELL_SIZE).floor())
	var last_cell: Vector2i = Vector2i((Vector2(plan.start + Vector2i.ONE * (ChunkData.CHUNK_SIZE + margin)) / CELL_SIZE).floor())
	var first: Vector2i = plan.start - Vector2i.ONE * ChunkData.PAD_SIZE
	var last: Vector2i = plan.start + Vector2i.ONE * (ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE - 1)
	for cell_z: int in range(first_cell.y, last_cell.y + 1):
		for cell_x: int in range(first_cell.x, last_cell.x + 1):
			var landmark: LandmarkPlan = get_site_or_null(Vector2i(cell_x, cell_z))
			if landmark == null:
				continue
			var center: Vector2i = Vector2i(landmark.origin.x, landmark.origin.z)
			var reach_with_trees: int = landmark.landmark.reach + TreePlacer.REACH
			if center != center.clamp(first - Vector2i.ONE * reach_with_trees, last + Vector2i.ONE * reach_with_trees):
				continue
			plan.landmarks.append(landmark)
			var reach: int = landmark.landmark.reach
			if center != center.clamp(first - Vector2i.ONE * reach, last + Vector2i.ONE * reach):
				continue
			var drawn: LandmarkPlan = get_landmark_or_null(Vector2i(cell_x, cell_z))
			for anchor: Vector3i in drawn.node_anchors:
				var node_rng: RandomNumberGenerator = RandomNumberGenerator.new()
				node_rng.seed = hash(anchor)
				plan.cave_nodes.append(_nodes.plan_cave_node(anchor, node_rng))
			var blocks: Dictionary[Vector3i, int] = drawn.blocks
			for block: Vector3i in blocks:
				var column: Vector2i = Vector2i(block.x, block.z)
				if column == column.clamp(first, last):
					plan.landmark_blocks[block] = blocks[block]
					plan.highest_landmark_block = maxi(plan.highest_landmark_block, block.y)
					plan.lowest_non_stone = mini(plan.lowest_non_stone, block.y)

func draw(canvas: ChunkCanvas, chunk_start: Vector3i, plan: ColumnPlan) -> void:
	for block: Vector3i in plan.landmark_blocks:
		var local_y: int = block.y - chunk_start.y
		if local_y == clampi(local_y, -ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE):
			canvas.replace(block - chunk_start, plan.landmark_blocks[block])

## The caches can't hold null, so a cell without a landmark has a plan whose landmark is null.
func get_landmark_or_null(cell: Vector2i) -> LandmarkPlan:
	if get_site_or_null(cell) == null:
		return null
	return _plans.get_plan(cell)

## Null when no landmark covers the column.
func find_at(column: Vector2i) -> LandmarkPlan:
	var first_cell: Vector2i = Vector2i((Vector2(column - Vector2i.ONE * MAX_REACH) / CELL_SIZE).floor())
	var last_cell: Vector2i = Vector2i((Vector2(column + Vector2i.ONE * MAX_REACH) / CELL_SIZE).floor())
	for cell_z: int in range(first_cell.y, last_cell.y + 1):
		for cell_x: int in range(first_cell.x, last_cell.x + 1):
			var site: LandmarkPlan = get_site_or_null(Vector2i(cell_x, cell_z))
			if site and site.is_near(column):
				return site
	return null

func get_site_or_null(cell: Vector2i) -> LandmarkPlan:
	var site: LandmarkPlan = _sites.get_plan(cell)
	return site if site.landmark else null

func _plan_landmark(cell: Vector2i) -> LandmarkPlan:
	var site: LandmarkPlan = get_site_or_null(cell)
	var plan: LandmarkPlan = LandmarkPlan.new(site.landmark, site.origin)
	var rng: RandomNumberGenerator = RandomNumberGenerator.new()
	rng.seed = hash(site.origin)
	site.landmark.draw(plan, rng, _shape)
	return plan

func _plan_site(cell: Vector2i) -> LandmarkPlan:
	var rng: RandomNumberGenerator = RandomNumberGenerator.new()
	rng.seed = hash(Vector4i(cell.x, cell.y, _seed, _SALT))
	var nothing: LandmarkPlan = LandmarkPlan.new(null, Vector3i.ZERO)
	if rng.randf() >= LANDMARK_CHANCE:
		return nothing
	var is_river_cell: bool = rng.randf() < RIVER_CELL_SHARE
	for spot_index: int in RIVER_SPOTS_TRIED if is_river_cell else SPOTS_TRIED:
		var column: Vector2i = cell * CELL_SIZE + Vector2i(rng.randi_range(0, CELL_SIZE - 1), rng.randi_range(0, CELL_SIZE - 1))
		var ground: int = _shape.get_surface_height(column.x, column.y)
		if is_river_cell != (ground < RiverCarver.WATER_LEVEL):
			continue
		var landmark: Landmark = _pick_landmark_or_null(_shape.get_biome(column.x, column.y).name, is_river_cell, rng.randf())
		if landmark == null:
			continue
		# In its own cell, or chunks far from the cell would miss it.
		column = landmark.find_center(column, _shape).clamp(cell * CELL_SIZE, (cell + Vector2i.ONE) * CELL_SIZE - Vector2i.ONE)
		ground = _shape.get_surface_height(column.x, column.y)
		if Vector2(column).length() < MIN_BLOCKS_TO_CENTER or not _fits(landmark, column):
			continue
		return LandmarkPlan.new(landmark, Vector3i(column.x, ground, column.y))
	return nothing

func _pick_landmark_or_null(biome_name: String, is_in_water: bool, roll: float) -> Landmark:
	var fitting: Array[Landmark] = LandmarkRegistry.landmarks.filter(func(landmark: Landmark) -> bool: return landmark.stands_in_water() == is_in_water and landmark.biomes.has(biome_name))
	if fitting.is_empty():
		return null
	var weights: PackedFloat32Array = PackedFloat32Array(fitting.map(func(landmark: Landmark) -> float: return landmark.weight))
	return fitting[NodePlacer.pick_weighted_index(weights, roll)]

func _fits(landmark: Landmark, column: Vector2i) -> bool:
	return landmark.fits(column, _shape) and _nodes.plan_nodes_near_chunk(column, landmark.reach + NodeFootprint.SIZE.x).is_empty()
