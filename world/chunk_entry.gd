class_name ChunkEntry extends RefCounted
# Manages the state of a Chunk

const CHUNK_SCENE: PackedScene = preload("res://world/chunk.scn")

enum State { 
	# Initial state: the data is being filled
	GENERATING, 
	# The data is complete. The chunk is ready for meshing
	GENERATED, 
	# The chunk has entered the render distance. The mesh is being generated
	MESHING, 
	# The chunk is ready to be shown
	READY 
}

var position: Vector3i
var state: State
var data: ChunkData
var node: Chunk
var is_dirty: bool

@warning_ignore("shadowed_variable")
func _init(position: Vector3i) -> void:
	self.position = position
	state = State.GENERATING
	is_dirty = false

func is_ready() -> bool:
	return state == State.READY

func is_generated() -> bool:
	return state == State.GENERATED

func is_generating() -> bool:
	return state == State.GENERATING
	
@warning_ignore("shadowed_variable")
func generated(data: ChunkData) -> void:
	self.data = data
	state = State.GENERATED if needs_mesh() else State.READY
	
@warning_ignore("shadowed_variable")
func meshed(node: Chunk) -> void:
	state = State.READY
	is_dirty = false
	if self.node and self.node != node:
		self.node.queue_free()
	self.node = node
	self.node.global_position = position * ChunkData.CHUNK_SIZE
	self.node.show()

func needs_mesh() -> bool:
	return not data.is_empty() and not data.is_enclosed

func unload() -> void:
	if node:
		node.queue_free()

func set_block(local_position: Vector3i, block_id: int) -> void:
	data = data.duplicate()
	data.set_block(local_position, block_id)
	is_dirty = true
