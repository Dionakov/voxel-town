class_name ChunkStreamer extends RefCounted
## Doesn't touch nodes or block data.

const LOOK_SECTORS: int = 16
const SECTOR_ANGLE: float = TAU / LOOK_SECTORS

var _map: ChunkMap
var _queue: ChunkQueue
var _generator: TerrainGenerator
var _world_height: int
var _unload_radius: int

var _center: Vector3i
var _is_started: bool = false
## Column offsets (dx, dz) inside the view circle, cheapest first for the current look sector.
## The offsets never change, so each sector's order is sorted once, the first time it's needed.
var _view_column_offsets: Array[Vector2i] = []
var _view_column_offsets_per_sector: Dictionary[int, Array] = {}
var _unsorted_view_column_offsets: Array[Vector2i] = []
var _look_weight: float
var _sector: int = 0
var _unload_column_offsets: Array[Vector2i] = []
## Progress of the scan of the view circle: next column offset index, -1 when done.
var _scan_index: int = -1
var _scan_layers: Array[int] = []
var _scan_jobs: Array[ChunkJob] = []

## look_weight: a column straight behind costs (1 + look_weight) times its distance, one straight
## ahead just its distance. 0 = nearest first, whatever the look direction.
func _init(map: ChunkMap, queue: ChunkQueue, generator: TerrainGenerator, load_radius: int, unload_radius: int, world_height: int, look_weight: float) -> void:
	_map = map
	_queue = queue
	_generator = generator
	_world_height = world_height
	_unload_radius = unload_radius
	_look_weight = look_weight
	_unsorted_view_column_offsets = _get_column_offsets_in_circle(load_radius)
	_view_column_offsets = _get_view_column_offsets(_sector)
	_unload_column_offsets = _get_column_offsets_in_circle(unload_radius)

func get_center() -> Vector3i:
	return _center

func is_scanning() -> bool:
	return _scan_index >= 0

## First center: nothing is loaded yet, so there's nothing to unload.
func start(center_chunk: Vector3i) -> void:
	_center = center_chunk
	_is_started = true
	_begin_scan()

## Only the horizontal part of direction counts: chunks are loaded by column. Snapped to one of
## LOOK_SECTORS directions, and the sector only changes once the look is well past its edge, so
## turning a little doesn't restart the scan every frame.
func set_look_direction(direction: Vector3) -> void:
	var horizontal: Vector2 = Vector2(direction.x, direction.z)
	if horizontal.length_squared() < 0.0001:
		return
	var angle: float = horizontal.angle()
	if absf(angle_difference(angle, _sector * SECTOR_ANGLE)) <= SECTOR_ANGLE * 0.75:
		return
	_sector = posmod(roundi(angle / SECTOR_ANGLE), LOOK_SECTORS)
	_view_column_offsets = _get_view_column_offsets(_sector)
	if _is_started:
		_begin_scan()

## Moves the loaded area. Unloading is immediate (cheap: one ring of columns); loading is a
## scan of the view circle, spread over frames by continue_scan().
func move_to(new_center: Vector3i) -> void:
	_unload_ring(_center, new_center)
	_center = new_center
	_begin_scan()

## Visits up to budget_usec worth of columns, queuing a GenerateAndMesh job for every chunk
## not loaded yet. When the whole circle is visited, the queue is replaced by the waiting jobs
## found, cheapest first: the ones of chunks that left the circle are dropped.
func continue_scan(budget_usec: int) -> void:
	if _scan_index < 0:
		return
	var start_usec: int = Time.get_ticks_usec()
	while _scan_index < _view_column_offsets.size():
		var offset: Vector2i = _view_column_offsets[_scan_index]
		_scan_index += 1
		for layer: int in _scan_layers:
			var chunk_position: Vector3i = Vector3i(_center.x + offset.x, layer, _center.z + offset.y)
			var entry: ChunkEntry = _map.get_entry(chunk_position)
			if entry == null:
				entry = _map.add(chunk_position)
				_queue.generate_and_mesh_chunk(entry, _generator, _map.get_edits_around(chunk_position))
			if entry.queued_job:
				_scan_jobs.append(entry.queued_job)
		if Time.get_ticks_usec() - start_usec >= budget_usec:
			return
	_queue.replace_pending(_scan_jobs)
	_scan_jobs = []
	_scan_index = -1

func _begin_scan() -> void:
	_scan_layers = _get_layers_by_distance(_center.y)
	_scan_jobs = []
	_scan_index = 0

## Unloads the columns that were in the old unload circle but aren't in the new one.
## Every entry is inside the old circle, so this ring is all there is to remove.
func _unload_ring(old_center: Vector3i, new_center: Vector3i) -> void:
	var unload_radius_squared: int = _unload_radius * _unload_radius
	var new_center_column: Vector2i = Vector2i(new_center.x, new_center.z)
	for offset: Vector2i in _unload_column_offsets:
		var column: Vector2i = Vector2i(old_center.x + offset.x, old_center.z + offset.y)
		if (column - new_center_column).length_squared() <= unload_radius_squared:
			continue
		for layer: int in _world_height:
			_map.remove(Vector3i(column.x, layer, column.y))

func _get_layers_by_distance(center_y: int) -> Array[int]:
	var layers: Array[int] = []
	layers.assign(range(_world_height))
	layers.sort_custom(func(a: int, b: int) -> bool: return absi(a - center_y) < absi(b - center_y))
	return layers

func _get_view_column_offsets(sector: int) -> Array[Vector2i]:
	if _view_column_offsets_per_sector.has(sector):
		var cached: Array[Vector2i] = []
		cached.assign(_view_column_offsets_per_sector[sector])
		return cached
	var look: Vector2 = Vector2.from_angle(sector * SECTOR_ANGLE)
	var cost_by_offset: Dictionary[Vector2i, float] = {}
	for offset: Vector2i in _unsorted_view_column_offsets:
		cost_by_offset[offset] = _get_look_cost(offset, look)
	var sorted: Array[Vector2i] = _unsorted_view_column_offsets.duplicate()
	sorted.sort_custom(func(a: Vector2i, b: Vector2i) -> bool: return cost_by_offset[a] < cost_by_offset[b])
	_view_column_offsets_per_sector[sector] = sorted
	return sorted

## The distance, stretched by up to (1 + _look_weight) as the column turns away from look:
## alignment goes from 1 (straight ahead) to -1 (straight behind).
func _get_look_cost(offset: Vector2i, look: Vector2) -> float:
	var distance: float = Vector2(offset).length()
	if distance == 0.0:
		return 0.0
	var alignment: float = Vector2(offset).dot(look) / distance
	return distance * (1.0 + _look_weight * (1.0 - alignment) * 0.5)

static func _get_column_offsets_in_circle(radius: int) -> Array[Vector2i]:
	var offsets: Array[Vector2i] = []
	for dx: int in range(-radius, radius + 1):
		for dz: int in range(-radius, radius + 1):
			if dx * dx + dz * dz <= radius * radius:
				offsets.append(Vector2i(dx, dz))
	return offsets
