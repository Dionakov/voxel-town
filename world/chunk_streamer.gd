class_name ChunkStreamer extends RefCounted
## Decides which chunks should exist around a center chunk: loads the view circle nearest
## first, unloads beyond the unload radius (hysteresis: stepping back and forth across a
## border doesn't unload and reload a row each time). Doesn't touch nodes or block data.

var _map: ChunkMap
var _queue: ChunkQueue
var _generator: TerrainGenerator
var _world_height: int
var _unload_radius: int
var _center: Vector3i
## Column offsets (dx, dz) inside the view circle, nearest first. They never change, so they're
## sorted once instead of on every border crossing.
var _view_column_offsets: Array[Vector2i] = []
var _unload_column_offsets: Array[Vector2i] = []
## Progress of the scan of the view circle: next column offset index, -1 when done.
var _scan_index: int = -1
var _scan_layers: Array[int] = []
## Waiting jobs found by the scan so far, nearest first.
var _scan_jobs: Array[ChunkJob] = []

func _init(map: ChunkMap, queue: ChunkQueue, generator: TerrainGenerator, load_radius: int, unload_radius: int, world_height: int) -> void:
	_map = map
	_queue = queue
	_generator = generator
	_world_height = world_height
	_unload_radius = unload_radius
	_view_column_offsets = _get_column_offsets_in_circle(load_radius)
	_view_column_offsets.sort_custom(func(a: Vector2i, b: Vector2i) -> bool:
		return a.length_squared() < b.length_squared())
	_unload_column_offsets = _get_column_offsets_in_circle(unload_radius)

func get_center() -> Vector3i:
	return _center

func is_scanning() -> bool:
	return _scan_index >= 0

## First center: nothing is loaded yet, so there's nothing to unload.
func start(center_chunk: Vector3i) -> void:
	_center = center_chunk
	_begin_scan()

## Moves the loaded area. Unloading is immediate (cheap: one ring of columns); loading is a
## scan of the view circle, spread over frames by continue_scan().
func move_to(new_center: Vector3i) -> void:
	_unload_ring(_center, new_center)
	_center = new_center
	_begin_scan()

## Visits up to budget_usec worth of columns, queuing a GenerateAndMesh job for every chunk
## not loaded yet. When the whole circle is visited, the queue is replaced by the waiting jobs
## found, nearest first: the ones of chunks that left the circle are dropped.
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

## Chunk layers ordered from the center's layer outward.
func _get_layers_by_distance(center_y: int) -> Array[int]:
	var layers: Array[int] = []
	layers.assign(range(_world_height))
	layers.sort_custom(func(a: int, b: int) -> bool: return absi(a - center_y) < absi(b - center_y))
	return layers

static func _get_column_offsets_in_circle(radius: int) -> Array[Vector2i]:
	var offsets: Array[Vector2i] = []
	for dx: int in range(-radius, radius + 1):
		for dz: int in range(-radius, radius + 1):
			if dx * dx + dz * dz <= radius * radius:
				offsets.append(Vector2i(dx, dz))
	return offsets
