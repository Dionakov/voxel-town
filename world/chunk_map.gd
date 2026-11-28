class_name ChunkMap extends RefCounted
## Every chunk the world knows about, by chunk position, and block access across chunks.
## Owns the entries and the set of edited chunks waiting for a re-mesh. Main thread only.

var _entries: Dictionary[Vector3i, ChunkEntry] = {}
## Edited chunks waiting for a re-mesh. A set, so nobody scans every entry each frame.
var _dirty: Dictionary[ChunkEntry, bool] = {}

func size() -> int:
	return _entries.size()

func get_entry(chunk_position: Vector3i) -> ChunkEntry:
	return _entries.get(chunk_position)

## A copy: safe to iterate while entries are added or removed.
func get_entries() -> Array[ChunkEntry]:
	var entries: Array[ChunkEntry] = []
	entries.assign(_entries.values())
	return entries

## Creates the entry of a chunk that isn't loaded yet. The caller queues its job.
func add(chunk_position: Vector3i) -> ChunkEntry:
	var entry: ChunkEntry = ChunkEntry.new(chunk_position)
	_entries[chunk_position] = entry
	return entry

## Forgets a chunk: frees its node and marks it unloaded, so its waiting jobs are skipped
## and the results of its running jobs are dropped.
func remove(chunk_position: Vector3i) -> void:
	var entry: ChunkEntry = _entries.get(chunk_position)
	if entry == null:
		return
	entry.unload()
	_dirty.erase(entry)
	_entries.erase(chunk_position)

## False for a job result whose chunk was unloaded, or unloaded and loaded again (a new entry
## at the same position): compares the entry object, not just the position.
func is_current(entry: ChunkEntry) -> bool:
	return not entry.is_unloaded and _entries.get(entry.position) == entry

func is_ready(chunk_position: Vector3i) -> bool:
	var entry: ChunkEntry = _entries.get(chunk_position)
	return entry != null and entry.is_ready()

## Returns air outside the loaded chunks.
func get_block(block_position: Vector3i) -> int:
	var entry: ChunkEntry = _entries.get(WorldCoords.block_to_chunk(block_position))
	# Data is what counts, not the mesh: a chunk being re-meshed after an edit is still solid.
	if entry == null or not entry.has_data():
		return ChunkData.AIR_ID
	return entry.data.get_block(WorldCoords.block_to_local(block_position))

## Returns false (and changes nothing) if the block's chunk isn't loaded.
## That's normal gameplay (e.g. building above the world), not an error.
func set_block(block_position: Vector3i, block_id: int) -> bool:
	var chunk_position: Vector3i = WorldCoords.block_to_chunk(block_position)
	var entry: ChunkEntry = _entries.get(chunk_position)
	if entry == null or not entry.has_data():
		return false

	var local_position: Vector3i = WorldCoords.block_to_local(block_position)
	_edit(entry, local_position, block_id)

	# The block is also in the padding of every neighbor touching it: 1 on a face, 3 on an edge,
	# 7 on a corner. Diagonal neighbors don't matter for face culling but will for ambient occlusion.
	for offset: Vector3i in _get_neighbor_offsets(local_position):
		var neighbor: ChunkEntry = _entries.get(chunk_position + offset)
		# Missing (above/below the world, not loaded) or still generating: nothing to update.
		# Known gap: a neighbor still generating gets the original block in its padding (Part 5).
		if neighbor == null or not neighbor.has_data():
			continue
		# local 0 seen from the -1 neighbor is its padding at 16; local 15 from the +1 neighbor is -1.
		_edit(neighbor, local_position - offset * ChunkData.CHUNK_SIZE, block_id)

	return true

## Edited chunks since the last call, to re-mesh. Dirty is cleared now, when the mesh job takes
## its snapshot, not when the mesh comes back: an edit made while the job runs dirties the chunk
## again, so another job follows.
func take_dirty() -> Array[ChunkEntry]:
	var dirty: Array[ChunkEntry] = []
	if _dirty.is_empty():
		return dirty
	dirty.assign(_dirty.keys())
	_dirty.clear()
	return dirty

func _edit(entry: ChunkEntry, local_position: Vector3i, block_id: int) -> void:
	entry.set_block(local_position, block_id)
	_dirty[entry] = true

## Offsets of the neighbor chunks whose padding contains this local position (not including
## the chunk itself): -1 on an axis where it's at 0, +1 where it's at CHUNK_SIZE - 1.
static func _get_neighbor_offsets(local_position: Vector3i) -> Array[Vector3i]:
	var offsets_per_axis: Array[PackedInt32Array] = []
	for axis: int in 3:
		var axis_offsets: PackedInt32Array = PackedInt32Array([0])
		if local_position[axis] == 0:
			axis_offsets.append(-1)
		elif local_position[axis] == ChunkData.CHUNK_SIZE - 1:
			axis_offsets.append(1)
		offsets_per_axis.append(axis_offsets)

	var offsets: Array[Vector3i] = []
	for offset_x: int in offsets_per_axis[0]:
		for offset_y: int in offsets_per_axis[1]:
			for offset_z: int in offsets_per_axis[2]:
				var offset: Vector3i = Vector3i(offset_x, offset_y, offset_z)
				if offset != Vector3i.ZERO:
					offsets.append(offset)
	return offsets
