class_name ChunkMap extends RefCounted
## Every chunk the world knows about, by chunk position, and block access across chunks.
## Owns the entries and the set of edited chunks waiting for a re-mesh. Main thread only.

var _entries: Dictionary[Vector3i, ChunkEntry] = {}

## The player's edits: the difference with the terrain generator's output. Outlives the entries.
## Chunk position -> {edit index -> block id}. Only the chunk owning a block records it; the
## copies in the neighbors' padding are derived from it. The inner dictionaries are never
## modified in place (copy, change, replace), so a job can hold them without a Mutex.
var _edits: Dictionary[Vector3i, Dictionary] = {}
## Incremented on every recorded edit: tells the autosave whether anything changed.
var _edit_revision: int = 0
## Edited chunks waiting for a re-mesh. A set, so nobody scans every entry each frame.
var _dirty: Dictionary[ChunkEntry, bool] = {}

## Edit index: 0..4095 over the 16³ chunk. Not ChunkData.coords_to_index(), which indexes the
## 18³ padded array.
static func local_to_edit_index(local_position: Vector3i) -> int:
	return local_position.y + local_position.x * ChunkData.CHUNK_SIZE + local_position.z * ChunkData.CHUNK_SIZE * ChunkData.CHUNK_SIZE

static func edit_index_to_local(index: int) -> Vector3i:
	var y: int = index % ChunkData.CHUNK_SIZE
	@warning_ignore("integer_division")
	var x: int = (index / ChunkData.CHUNK_SIZE) % ChunkData.CHUNK_SIZE
	@warning_ignore("integer_division")
	var z: int = index / (ChunkData.CHUNK_SIZE * ChunkData.CHUNK_SIZE)
	return Vector3i(x, y, z)

## Applies to data (the 18³ array of the chunk at offset zero) its own edits and the neighbors'
## edits that fall in its padding. edits_around comes from get_edits_around().
## Pure function on its arguments: safe on a worker. data must be the caller's own copy.
static func apply_edits(data: ChunkData, edits_around: Dictionary[Vector3i, Dictionary]) -> void:
	for offset: Vector3i in edits_around:
		var chunk_edits: Dictionary = edits_around[offset]
		var offset_blocks: Vector3i = offset * ChunkData.CHUNK_SIZE
		for index: int in chunk_edits:
			# The neighbor's local x = 15 is this chunk's x = -1.
			var local_position: Vector3i = edit_index_to_local(index) + offset_blocks
			if ChunkData.are_coords_out_of_bounds(local_position):
				continue
			# Nodes are permanent: an old edit where a node now stands is dropped.
			if BlockRegistry.is_node_part(data.get_block(local_position)):
				continue
			data.set_block(local_position, chunk_edits[index])

## The whole store, for saving. Don't modify it.
func get_edits() -> Dictionary[Vector3i, Dictionary]:
	return _edits

## Replaces the store (loading). Call before any chunk is queued.
func set_edits(edits: Dictionary[Vector3i, Dictionary]) -> void:
	_edits = edits
	_edit_revision += 1

func get_edit_revision() -> int:
	return _edit_revision

## The edits a chunk needs: its own and its 26 neighbors', by offset. References to the inner
## dictionaries, not copies: they're never modified in place, so this is a valid snapshot.
func get_edits_around(chunk_position: Vector3i) -> Dictionary[Vector3i, Dictionary]:
	var edits_around: Dictionary[Vector3i, Dictionary] = {}
	if _edits.is_empty():
		return edits_around
	for dx: int in range(-1, 2):
		for dy: int in range(-1, 2):
			for dz: int in range(-1, 2):
				var offset: Vector3i = Vector3i(dx, dy, dz)
				var chunk_edits: Variant = _edits.get(chunk_position + offset)
				if chunk_edits != null:
					edits_around[offset] = chunk_edits
	return edits_around

## A chunk whose job result is older than the store (an edit touched its padding while it was
## generating): applies the store again on the main thread and queues a re-mesh.
func apply_late_edits(entry: ChunkEntry) -> void:
	entry.has_stale_edits = false
	var data: ChunkData = entry.data.duplicate()
	apply_edits(data, get_edits_around(entry.position))
	entry.replace_data(data)
	_dirty[entry] = true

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

## Returns false (and changes nothing) if the block's chunk isn't loaded, or if the block is
## part of a resource node. That's normal gameplay (e.g. building above the world), not an error.
func set_block(block_position: Vector3i, block_id: int) -> bool:
	var chunk_position: Vector3i = WorldCoords.block_to_chunk(block_position)
	var entry: ChunkEntry = _entries.get(chunk_position)
	if entry == null or not entry.has_data():
		return false

	var local_position: Vector3i = WorldCoords.block_to_local(block_position)
	var current_id: int = entry.data.get_block(local_position)
	if current_id == block_id:
		return true
	# Nodes are permanent: nothing replaces them.
	if BlockRegistry.is_node_part(current_id):
		return false

	_edit(entry, local_position, block_id)
	_store_edit(chunk_position, local_position, block_id)

	# The block is also in the padding of every neighbor touching it: 1 on a face, 3 on an edge,
	# 7 on a corner. Diagonal neighbors don't matter for face culling but will for ambient occlusion.
	for offset: Vector3i in _get_neighbor_offsets(local_position):
		var neighbor: ChunkEntry = _entries.get(chunk_position + offset)
		# Missing: above/below the world or not loaded. The store has the edit for when it loads.
		if neighbor == null:
			continue
		# Still generating: its job's snapshot is older than this edit. Fixed when it arrives.
		if not neighbor.has_data():
			neighbor.has_stale_edits = true
			continue
		# local 0 seen from the -1 neighbor is its padding at 16; local 15 from the +1 neighbor is -1.
		_edit(neighbor, local_position - offset * ChunkData.CHUNK_SIZE, block_id)

	return true

## Copy, change, replace: a job may hold the previous dictionary.
func _store_edit(chunk_position: Vector3i, local_position: Vector3i, block_id: int) -> void:
	var chunk_edits: Dictionary = (_edits.get(chunk_position, {}) as Dictionary).duplicate()
	# Not detected: putting back the generated block still counts as an edit (harmless).
	chunk_edits[local_to_edit_index(local_position)] = block_id
	_edits[chunk_position] = chunk_edits
	_edit_revision += 1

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
