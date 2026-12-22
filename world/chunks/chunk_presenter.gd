class_name ChunkPresenter extends Node3D
## The only place that creates chunk nodes: they're its children. Main thread only.

const CHUNK_SCENE: PackedScene = preload("res://world/chunks/chunk.scn")

var _map: ChunkMap
var _waiting: Array[ChunkJob] = []

func _init(map: ChunkMap) -> void:
	_map = map
	name = "Chunks"


func _exit_tree() -> void:
	for job: ChunkJob in _waiting:
		job.discard()
	_waiting.clear()

func get_waiting_count() -> int:
	return _waiting.size()

func add_results(jobs: Array[ChunkJob]) -> void:
	_waiting.append_array(jobs)

## At least one is applied per frame.
func apply(budget_usec: int) -> void:
	if _waiting.is_empty():
		return
	var start_usec: int = Time.get_ticks_usec()
	var applied_count: int = 0
	while applied_count < _waiting.size():
		_apply(_waiting[applied_count])
		applied_count += 1
		if Time.get_ticks_usec() - start_usec >= budget_usec:
			break
	_waiting = _waiting.slice(applied_count)

func _apply(job: ChunkJob) -> void:
	if not _map.is_current(job.chunk):
		job.discard()
		return
	match job.type:
		ChunkJob.Type.GENERATE_AND_MESH:
			_on_chunk_loaded(job)
		ChunkJob.Type.MESH:
			_on_chunk_remeshed(job)

## First load. The job applied the stored edits it was given. If an edit touched this chunk's
## padding since (it was generating, set_block() marked it), apply the store again and re-mesh:
## the mesh shown until then is the job's.
func _on_chunk_loaded(job: ChunkJob) -> void:
	var entry: ChunkEntry = job.chunk
	entry.loaded(job.result_data, _build_node(entry, job.result_surfaces, job.result_data))
	_add_boulders(entry)
	if entry.has_stale_edits:
		_map.apply_late_edits(entry)

## Every edit queues its own job, so only the newest result matters.
func _on_chunk_remeshed(job: ChunkJob) -> void:
	var entry: ChunkEntry = job.chunk
	if job.data_version <= entry.meshed_version:
		# An older mesh arriving after a newer one: showing it would bring back an edited block.
		job.discard()
		return
	entry.meshed(_build_node(entry, job.result_surfaces, entry.data), job.data_version)

## Returns the node showing these surfaces, or null when there is nothing to draw. A chunk with
## node anchors always gets one: its boulders live under it. An edit reuses the node that's
## already shown: no free + instantiate, no flicker, and the boulders stay.
func _build_node(entry: ChunkEntry, surfaces: ChunkSurfaces, data: ChunkData) -> Chunk:
	if surfaces.is_empty() and data.node_anchors.is_empty():
		return null
	var chunk_node: Chunk = entry.node
	if chunk_node == null:
		chunk_node = CHUNK_SCENE.instantiate()
		add_child(chunk_node)
	chunk_node.apply_surfaces(surfaces)
	return chunk_node

## Null if the anchor's chunk isn't loaded.
func get_boulder(anchor: Vector3i) -> Boulder:
	var entry: ChunkEntry = _map.get_entry(WorldCoords.block_to_chunk(anchor))
	if entry == null or entry.node == null:
		return null
	for child: Node in entry.node.get_children():
		if child is Boulder and child.anchor == anchor:
			return child
	return null

## One boulder per anchor, under the chunk node: freed with it when the chunk unloads.
func _add_boulders(entry: ChunkEntry) -> void:
	var chunk_origin: Vector3i = entry.position * ChunkData.CHUNK_SIZE
	for local_anchor: Vector3i in entry.data.node_anchors:
		var block: BlockType = BlockRegistry.get_type(entry.data.get_block(local_anchor))
		entry.node.add_child(Boulder.new(chunk_origin + local_anchor, local_anchor, block))
