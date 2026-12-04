extends Node
## Part 3.5 race test: runs main.tscn with a 300 ms delay on every chunk job, so edits and
## unloads land while jobs are running. Run this scene (F6) and read the output.

const MAIN_SCENE: PackedScene = preload("res://main.tscn")
const JOB_DELAY_MS: int = 300

var _world: World
var _player: Player
var _failures: int = 0

func _ready() -> void:
	var main: Node = MAIN_SCENE.instantiate()
	_world = main.get_node("World")
	_player = main.get_node("Player")
	# Exports must be set before World._ready(), which reads them.
	_world.artificial_job_delay_ms = JOB_DELAY_MS
	add_child(main)
	_run.call_deferred()

func _run() -> void:
	while _world.is_loading:
		await get_tree().process_frame
	print("--- World race test (job delay %d ms) ---" % JOB_DELAY_MS)

	await _test_edit_during_job()
	await _wait_for_neighbors_of_player_chunk()
	_test_corner_edit_updates_neighbors()
	await _test_leave_and_come_back()

	print("--- %s ---" % ("ALL PASSED" if _failures == 0 else "%d FAILED" % _failures))
	# Quit while hundreds of jobs are still queued/running: _exit_tree must wait for them cleanly.
	var queue_stats: Dictionary = _world.get_queue_stats()
	print("Quitting with %d jobs pending and %d running..." % [queue_stats.pending, queue_stats.running])
	get_tree().quit()

func _test_edit_during_job() -> void:
	var block_position: Vector3i = WorldCoords.world_to_block(_player.global_position) + Vector3i.DOWN
	var chunk: ChunkEntry = _world.get_chunk_entry(WorldCoords.block_to_chunk(block_position))
	_world.set_block(block_position, ChunkData.AIR_ID)
	_check("data changes immediately", _world.get_block(block_position) == ChunkData.AIR_ID)
	_check("chunk stays READY while re-meshing (still solid for raycast/physics)", chunk.is_ready())

	# Second edit while the first re-mesh job is still sleeping.
	await get_tree().create_timer(0.1).timeout
	var second_position: Vector3i = block_position + Vector3i.DOWN
	_world.set_block(second_position, ChunkData.AIR_ID)

	await get_tree().create_timer(JOB_DELAY_MS * 3 / 1000.0).timeout
	_check("both edits kept in the data", _world.get_block(block_position) == ChunkData.AIR_ID and _world.get_block(second_position) == ChunkData.AIR_ID)
	_check("shown mesh is the latest version (v%d == v%d)" % [chunk.meshed_version, chunk.version], chunk.meshed_version == chunk.version)

func _wait_for_neighbors_of_player_chunk() -> void:
	var chunk_position: Vector3i = WorldCoords.world_to_chunk(_player.global_position)
	for offset: Vector3i in [Vector3i(-1, 0, 0), Vector3i(0, 0, -1), Vector3i(-1, 0, -1)]:
		while not _world.get_chunk_entry(chunk_position + offset).has_data():
			await get_tree().process_frame

func _test_corner_edit_updates_neighbors() -> void:
	var chunk_position: Vector3i = WorldCoords.world_to_chunk(_player.global_position)
	# Local (0, 5, 0): touches the -X, -Z and -X-Z neighbors.
	var block_position: Vector3i = chunk_position * ChunkData.CHUNK_SIZE + Vector3i(0, 5, 0)
	_world.set_block(block_position, ChunkData.DIRT_ID)
	for offset: Vector3i in [Vector3i(-1, 0, 0), Vector3i(0, 0, -1), Vector3i(-1, 0, -1)]:
		var neighbor: ChunkEntry = _world.get_chunk_entry(chunk_position + offset)
		if neighbor == null or not neighbor.has_data():
			continue
		var padding_position: Vector3i = Vector3i(0, 5, 0) - offset * ChunkData.CHUNK_SIZE
		_check("neighbor %s padding %s updated" % [offset, padding_position], neighbor.data.get_block(padding_position) == ChunkData.DIRT_ID)

func _test_leave_and_come_back() -> void:
	var here: Vector3i = WorldCoords.world_to_chunk(_player.global_position)
	var far_away: Vector3i = here + Vector3i(100, 0, 0)
	# Unload everything around us (jobs in flight), then come back right away: new entries,
	# while the old jobs are still running. Their results must be dropped.
	_world.set_focus_chunk(far_away)
	_world.set_focus_chunk(here)
	# Long enough for the old jobs to finish (and be dropped) and new ones to be applied.
	await get_tree().create_timer(JOB_DELAY_MS * 8 / 1000.0).timeout

	var nodes_per_position: Dictionary[Vector3i, int] = {}
	for child: Node in _world.get_node("Chunks").get_children():
		if child is Chunk and not child.is_queued_for_deletion():
			var position: Vector3i = WorldCoords.world_to_chunk((child as Chunk).position)
			nodes_per_position[position] = nodes_per_position.get(position, 0) + 1
	var duplicates: int = nodes_per_position.values().filter(func(count: int) -> bool: return count > 1).size()
	_check("no chunk drawn twice after leaving and coming back (%d positions shown)" % nodes_per_position.size(), duplicates == 0)

	var stale_nodes: int = 0
	for chunk_position: Vector3i in nodes_per_position:
		var entry: ChunkEntry = _world.get_chunk_entry(chunk_position)
		if entry == null or entry.node == null or entry.node.position != Vector3(chunk_position * ChunkData.CHUNK_SIZE):
			stale_nodes += 1
	_check("every shown node belongs to a current entry", stale_nodes == 0)

func _check(test_name: String, passed: bool) -> void:
	if passed:
		print("SUCCESS [%s]" % test_name)
	else:
		_failures += 1
		printerr("FAILURE [%s]" % test_name)
