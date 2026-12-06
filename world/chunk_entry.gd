class_name ChunkEntry extends RefCounted
# Manages the state of a Chunk

enum State { 
	# Initial state: its GenerateAndMesh job is waiting or running. No data yet.
	GENERATING, 
	# Data, mesh and collision applied (or nothing to draw). Stays READY while an edit re-meshes it.
	READY 
}

var position: Vector3i
var state: State = State.GENERATING
## Never modified in place: edits replace it with an edited copy, so a job holding the
## previous ChunkData keeps a consistent snapshot without a Mutex.
var data: ChunkData
var node: Chunk
## Incremented on every edit. Mesh jobs remember the version they were built from.
var version: int = 0
## Version of the mesh currently shown, -1 before the first one.
var meshed_version: int = -1
## Set when the World forgets this entry: its pending jobs are skipped and its results dropped.
var is_unloaded: bool = false
## Its GenerateAndMesh job still waiting in the ChunkQueue (not started), if any. Lets the World
## move it to the front when the player comes closer.
var queued_job: ChunkJob
## Set when an edit touched this chunk's padding while it was generating: its job's edit
## snapshot is older than the store. ChunkPresenter applies the store again when it arrives.
var has_stale_edits: bool = false

@warning_ignore("shadowed_variable")
func _init(position: Vector3i) -> void:
	self.position = position

func is_ready() -> bool:
	return state == State.READY

func is_generating() -> bool:
	return state == State.GENERATING

## The blocks can be read (and edited), whatever the state of the mesh.
func has_data() -> bool:
	return data != null

## First load: data and mesh arrive together. new_node is null when there is nothing to draw.
func loaded(chunk_data: ChunkData, new_node: Chunk) -> void:
	data = chunk_data
	meshed(new_node, version)

## new_node is null when there is nothing to draw (the chunk became empty or enclosed).
func meshed(new_node: Chunk, mesh_version: int) -> void:
	state = State.READY
	meshed_version = mesh_version
	if node and node != new_node:
		node.queue_free()
	node = new_node
	if node:
		# World sits at the origin, so local position == global position.
		node.position = position * ChunkData.CHUNK_SIZE

func needs_mesh() -> bool:
	return data.needs_mesh()

func unload() -> void:
	is_unloaded = true
	if node:
		node.queue_free()
		node = null

func set_block(local_position: Vector3i, block_id: int) -> void:
	data = data.duplicate()
	data.set_block(local_position, block_id)
	version += 1

## Replaces the data with an edited copy made by the caller.
func replace_data(new_data: ChunkData) -> void:
	data = new_data
	version += 1
