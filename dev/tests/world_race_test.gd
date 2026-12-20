extends Node
## Part 3.5 race test: runs main.tscn with a 300 ms delay on every chunk job, so edits and
## unloads land while jobs are running. Part 8: edits survive unloading, and border edits next
## to a generating chunk reach its padding. Run this scene (F6) and read the output.

const MAIN_SCENE: PackedScene = preload("res://main.tscn")
const JOB_DELAY_MS: int = 300

var _world: World
var _player: Player
var _failures: int = 0

func _ready() -> void:
	var main: Main = MAIN_SCENE.instantiate()
	_world = main.get_node("World")
	_player = main.get_node("Player")
	# Exports must be set before World._ready(), which reads them.
	_world.artificial_job_delay_ms = JOB_DELAY_MS
	# Never touch the player's save. get_tree().quit() doesn't save.
	main.world_name = "race_test"
	main.start_fresh = true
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
	await _test_edits_survive_unload()
	await _test_border_edit_next_to_generating_chunk()

	print("--- %s ---" % ("ALL PASSED" if _failures == 0 else "%d FAILED" % _failures))
	# Quit while hundreds of jobs are still queued/running: _exit_tree must wait for them cleanly.
	var queue_stats: Dictionary = _world.get_queue_stats()
	print("Quitting with %d jobs pending and %d running..." % [queue_stats.pending, queue_stats.running])
	get_tree().quit()

func _test_edit_during_job() -> void:
	var block_position: Vector3i = WorldCoords.world_to_block(_player.global_position) + Vector3i.DOWN
	var chunk: ChunkEntry = _world.get_chunk_entry(WorldCoords.block_to_chunk(block_position))
	_world.set_block(block_position, BlockRegistry.AIR_ID)
	_check("data changes immediately", _world.get_block(block_position) == BlockRegistry.AIR_ID)
	_check("chunk stays READY while re-meshing (still solid for raycast/physics)", chunk.is_ready())

	# Second edit while the first re-mesh job is still sleeping.
	await get_tree().create_timer(0.1).timeout
	var second_position: Vector3i = block_position + Vector3i.DOWN
	_world.set_block(second_position, BlockRegistry.AIR_ID)

	await get_tree().create_timer(JOB_DELAY_MS * 3 / 1000.0).timeout
	_check("both edits kept in the data", _world.get_block(block_position) == BlockRegistry.AIR_ID and _world.get_block(second_position) == BlockRegistry.AIR_ID)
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
	_world.set_block(block_position, BlockRegistry.DIRT_ID)
	for offset: Vector3i in [Vector3i(-1, 0, 0), Vector3i(0, 0, -1), Vector3i(-1, 0, -1)]:
		var neighbor: ChunkEntry = _world.get_chunk_entry(chunk_position + offset)
		if neighbor == null or not neighbor.has_data():
			continue
		var padding_position: Vector3i = Vector3i(0, 5, 0) - offset * ChunkData.CHUNK_SIZE
		_check("neighbor %s padding %s updated" % [offset, padding_position], neighbor.data.get_block(padding_position) == BlockRegistry.DIRT_ID)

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

## Part 8.2: an edit on a corner comes back after its chunks unload and reload, padding included.
func _test_edits_survive_unload() -> void:
	var here: Vector3i = WorldCoords.world_to_chunk(_player.global_position)
	await _wait_for_data(here, [Vector3i.ZERO])
	# Local (15, 6, 15): touches the +X, +Z and +X+Z neighbors.
	var local_position: Vector3i = Vector3i(15, 6, 15)
	var block_position: Vector3i = here * ChunkData.CHUNK_SIZE + local_position
	_world.set_block(block_position, BlockRegistry.DIRT_ID)

	_world.set_focus_chunk(here + Vector3i(100, 0, 0))
	_check("chunk unloaded", _world.get_chunk_entry(here) == null)
	_world.set_focus_chunk(here)
	var offsets: Array[Vector3i] = [Vector3i.ZERO, Vector3i(1, 0, 0), Vector3i(0, 0, 1), Vector3i(1, 0, 1)]
	if not await _wait_for_data(here, offsets):
		_check("chunks reloaded in time", false)
		return
	_check("edit back after reload", _world.get_block(block_position) == BlockRegistry.DIRT_ID)
	for offset: Vector3i in offsets.slice(1):
		var padding_position: Vector3i = local_position - offset * ChunkData.CHUNK_SIZE
		_check("reloaded neighbor %s padding %s has the edit" % [offset, padding_position], _world.get_chunk_entry(here + offset).data.get_block(padding_position) == BlockRegistry.DIRT_ID)

## Part 8.3: an edit on the border of a loaded chunk and a generating one. The generating one's
## job snapshot is older than the edit: its padding must still get it.
func _test_border_edit_next_to_generating_chunk() -> void:
	# Move the player too: left behind in unloaded chunks, they'd fall and pull the focus back.
	var far_column: Vector2i = Vector2i(roundi(_player.global_position.x) + 200 * ChunkData.CHUNK_SIZE, roundi(_player.global_position.z))
	var spawn: Vector3i = _world.get_spawn_position(far_column)
	_player.respawn(spawn)
	var far_away: Vector3i = WorldCoords.block_to_chunk(spawn)
	_world.set_focus_chunk(far_away)
	var face_offsets: Array[Vector3i] = [Vector3i(1, 0, 0), Vector3i(-1, 0, 0), Vector3i(0, 0, 1), Vector3i(0, 0, -1), Vector3i(0, 1, 0), Vector3i(0, -1, 0)]
	var deadline_msec: int = Time.get_ticks_msec() + 10000
	while Time.get_ticks_msec() < deadline_msec:
		var loaded: ChunkEntry = _world.get_chunk_entry(far_away)
		if loaded != null and loaded.has_data():
			for offset: Vector3i in face_offsets:
				var generating: ChunkEntry = _world.get_chunk_entry(far_away + offset)
				if generating == null or generating.has_data():
					continue
				# The block of the loaded chunk on the face touching the generating one.
				var local_position: Vector3i = Vector3i(8, 8, 8)
				for axis: int in 3:
					if offset[axis] != 0:
						local_position[axis] = 15 if offset[axis] > 0 else 0
				var block_id: int = BlockRegistry.DIRT_ID if loaded.data.get_block(local_position) != BlockRegistry.DIRT_ID else BlockRegistry.STONE_ID
				_world.set_block(far_away * ChunkData.CHUNK_SIZE + local_position, block_id)
				_check("generating neighbor marked stale", generating.has_stale_edits)
				while not generating.is_ready() or generating.meshed_version != generating.version:
					if generating.is_unloaded or Time.get_ticks_msec() > deadline_msec:
						_check("generating neighbor loaded in time", false)
						return
					await get_tree().process_frame
				var padding_position: Vector3i = local_position - offset * ChunkData.CHUNK_SIZE
				_check("late neighbor %s padding %s has the edit" % [offset, padding_position], generating.data.get_block(padding_position) == block_id)
				_check("late neighbor no longer stale", not generating.has_stale_edits)
				return
		await get_tree().process_frame
	_check("found a loaded chunk next to a generating one", false)

## Waits until every chunk at center + offset has data. False after a timeout.
func _wait_for_data(center: Vector3i, offsets: Array[Vector3i]) -> bool:
	var deadline_msec: int = Time.get_ticks_msec() + 10000
	for offset: Vector3i in offsets:
		while true:
			var entry: ChunkEntry = _world.get_chunk_entry(center + offset)
			if entry != null and entry.has_data():
				break
			if Time.get_ticks_msec() > deadline_msec:
				return false
			await get_tree().process_frame
	return true

func _check(test_name: String, passed: bool) -> void:
	if passed:
		print("SUCCESS [%s]" % test_name)
	else:
		_failures += 1
		printerr("FAILURE [%s]" % test_name)
