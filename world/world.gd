class_name World extends Node3D
## The work is delegated:
## - ChunkMap: the chunk entries, and block access across chunks
## - ChunkStreamer: which chunks should exist around the focus
## - ChunkQueue: the jobs, run on worker threads
## - ChunkPresenter (the "Chunks" child): finished jobs -> meshes, collision and nodes
## World doesn't know the player: Main gives it a focus with start(), set_focus_chunk() and
## set_focus_direction().

## In chunks. Covers Terrain.MAX_SURFACE_HEIGHT plus a tree on top.
const WORLD_HEIGHT: int = 9

signal area_loading
## The focus chunk and the one below it are ready.
signal area_ready(world: World)
signal job_stats(average_duration_us_per_type: Dictionary[ChunkJob.Type, float], completed_per_second_per_type: Dictionary[ChunkJob.Type, float])

## In chunks.
@export var load_radius: int = 8
## Chunks are unloaded this many chunks beyond load_radius (hysteresis: stepping back and forth
## across a border doesn't unload and reload a row each time).
@export var unload_radius_delta: int = 2
## How much the look direction reorders loading: a chunk straight behind loads with chunks
## (1 + this) times farther ahead. 0 = nearest first.
@export_range(0.0, 3.0, 0.1) var look_direction_weight: float = 1.0

@export_group("Debug")
## Off: chunk jobs run on the main thread. Use it to tell a race from an ordinary logic bug.
@export var use_threads: bool = true
## Added at the end of every chunk job, to make races likely (try 300). Keep at 0 to play.
@export var artificial_job_delay_ms: int = 0
## Main-thread time per frame for applying finished jobs (add_child, first use of collision).
## At least one result is applied per frame.
@export var apply_budget_usec: int = 2000
@export var scan_budget_usec: int = 1500

var is_loading: bool:
	set(value):
		if value == is_loading:
			return

		is_loading = value
		if value:
			area_loading.emit()
		else:
			area_ready.emit(self)

var terrain_generator: TerrainGenerator
var terrain_seed: int
var _map: ChunkMap = ChunkMap.new()
var _queue: ChunkQueue = ChunkQueue.new()
var _streamer: ChunkStreamer
var _presenter: ChunkPresenter
## The streamer's center only follows its column.
var _focus_chunk: Vector3i

func _init() -> void:
	_queue.job_stats.connect(job_stats.emit)

func _ready() -> void:
	# Exported values are assigned after _init(), so anything that reads them goes here.
	# The generator waits for setup(): the seed comes from the save.
	_queue.use_threads = use_threads
	_queue.artificial_delay_ms = artificial_job_delay_ms
	_presenter = ChunkPresenter.new(_map)
	add_child(_presenter)
	Performance.add_custom_monitor("Loaded chunks", func(): return count_chunks()["with_node"])
	Performance.add_custom_monitor("Jobs in flight", func(): return _queue.get_running_count())
	Performance.add_custom_monitor("Pending jobs", func(): return _queue.get_pending_count())

func _exit_tree() -> void:
	# Running tasks still use our jobs and the generator: wait for them before we're freed.
	_queue.wait_for_all()

## Call once, before start(), get_spawn_position() and get_biome().
func setup(new_terrain_seed: int, edits: Dictionary[Vector3i, Dictionary]) -> void:
	terrain_seed = new_terrain_seed
	terrain_generator = TerrainGenerator.new(terrain_seed)
	_map.set_edits(edits)
	_streamer = ChunkStreamer.new(_map, _queue, terrain_generator, load_radius, load_radius + unload_radius_delta, WORLD_HEIGHT, look_direction_weight)

## For saving. Don't modify it.
func get_edits() -> Dictionary[Vector3i, Dictionary]:
	return _map.get_edits()

func get_edit_revision() -> int:
	return _map.get_edit_revision()

## Behind the loading screen, so the first scan isn't spread over frames.
func start(focus_block_position: Vector3i) -> void:
	if _streamer == null:
		push_error("World.start() called before World.setup()")
		return
	_focus_chunk = WorldCoords.block_to_chunk(focus_block_position)
	is_loading = true
	_streamer.start(_focus_chunk)
	_streamer.continue_scan(1 << 62)

func set_focus_chunk(chunk_position: Vector3i) -> void:
	_focus_chunk = chunk_position
	var center: Vector3i = _streamer.get_center()
	if center.x != chunk_position.x or center.z != chunk_position.z:
		_streamer.move_to(chunk_position)
	if not _is_area_ready():
		is_loading = true

## Chunks in front of direction load first. Cheap to call every frame.
func set_focus_direction(direction: Vector3) -> void:
	if _streamer != null:
		_streamer.set_look_direction(direction)

## Uses the generator, not the chunks, so it works before anything is loaded.
func get_spawn_position(column: Vector2i) -> Vector3i:
	return Vector3i(column.x, 1 + terrain_generator.get_surface_height(column.x, column.y), column.y)

func get_biome(block_position: Vector3i) -> BiomeDefinition:
	return terrain_generator.get_biome(block_position.x, block_position.z)

## Returns air outside the loaded chunks.
func get_block(block_position: Vector3i) -> int:
	return _map.get_block(block_position)

## Returns false (and changes nothing) if the block's chunk isn't loaded.
## That's normal gameplay (e.g. building above the world), not an error.
func set_block(block_position: Vector3i, block_id: int) -> bool:
	return _map.set_block(block_position, block_id)

func find_node_anchor(block_position: Vector3i) -> Variant:
	return NodeFootprint.find_anchor(block_position, get_block)

func find_boulder(anchor: Vector3i) -> Boulder:
	return _presenter.find_boulder(anchor)

func find_nearest_node_anchor(block_position: Vector3i) -> Vector3i:
	return terrain_generator.find_nearest_node_anchor(block_position.x, block_position.z)

func is_solid(block_position: Vector3i) -> bool:
	return BlockRegistry.get_type(get_block(block_position)).is_solid

func is_water(block_position: Vector3i) -> bool:
	return get_block(block_position) == BlockRegistry.WATER_ID

## Water doesn't flow, but it fills a hole dug beside or below it.
func get_block_left_by_digging(block_position: Vector3i) -> int:
	for direction: Vector3i in [Vector3i.UP, Vector3i.LEFT, Vector3i.RIGHT, Vector3i.FORWARD, Vector3i.BACK]:
		if is_water(block_position + direction):
			return BlockRegistry.WATER_ID
	return BlockRegistry.AIR_ID

## What the player can aim at: solid blocks and plants.
func is_targetable(block_position: Vector3i) -> bool:
	var block_id: int = get_block(block_position)
	return BlockRegistry.get_type(block_id).is_solid or BlockRegistry.is_plant(block_id)

## Debug and tests: the entry at this chunk position, or null.
func get_chunk_entry(chunk_position: Vector3i) -> ChunkEntry:
	return _map.get_entry(chunk_position)

func get_queue_stats() -> Dictionary:
	return {
		"pending": _queue.get_pending_count(),
		"running": _queue.get_running_count(),
		"waiting_to_apply": _presenter.get_waiting_count(),
	}

## Walks every entry: call it on demand, not every frame.
func count_chunks() -> Dictionary:
	var states: Dictionary[String, int] = {}
	var with_data: int = 0
	var with_node: int = 0
	for entry: ChunkEntry in _map.get_entries():
		var state_name: String = ChunkEntry.State.keys()[entry.state]
		states[state_name] = states.get(state_name, 0) + 1
		if entry.has_data():
			with_data += 1
		if entry.node:
			with_node += 1
	return {"entries": _map.size(), "with_data": with_data, "with_node": with_node, "states": states}

func _process(delta: float) -> void:
	if _streamer == null:
		return
	_streamer.continue_scan(scan_budget_usec)
	_presenter.add_results(_queue.get_completed(delta))
	_presenter.apply(apply_budget_usec)
	for entry: ChunkEntry in _map.take_dirty():
		_queue.remesh_chunk(entry)

func _physics_process(_delta: float) -> void:
	if is_loading and _is_area_ready():
		is_loading = false

## The focus chunk and the one below have collision. Outside the world's layers, the nearest
## layer counts: above the top there's nothing to stand on, below the bottom the player falls
## (and Main respawns them) instead of being frozen.
func _is_area_ready() -> bool:
	var layer: int = clampi(_focus_chunk.y, 0, WORLD_HEIGHT - 1)
	var chunk_position: Vector3i = Vector3i(_focus_chunk.x, layer, _focus_chunk.z)
	if not _map.is_ready(chunk_position):
		return false
	return layer == 0 or _map.is_ready(chunk_position + Vector3i.DOWN)
