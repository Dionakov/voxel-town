class_name World extends Node3D

const WORLD_SIZE: int = 4

signal world_built(world: World)

signal mesh_built(time_us: int, vertices: int, faces: int)
signal collision_built(time_us: int)

@export var chunk_scene: PackedScene

var chunks: Dictionary[Vector3i, Chunk] = {}

func get_block(world_position: Vector3):
	var chunk_position = to_chunk_position(world_position)
	var chunk: Chunk = chunks.get(chunk_position)
	if chunk == null:
		return ChunkData.AIR_ID
	
	return chunk.chunk_data.get_block(to_local_position(world_position))
	
	
func set_block(world_position: Vector3, block_id: int):
	var chunk_position = to_chunk_position(world_position)
	var chunk: Chunk = chunks.get(chunk_position)
	if chunk == null:
		printerr("Chunk at ", chunk_position, " is not loaded")
		return
	
	chunk.chunk_data.set_block(to_local_position(world_position), block_id)
	chunk.is_dirty = true

func is_solid(block_position: Vector3i) -> bool:
	var block_type_id = get_block(block_position)
	return BlockRegistry.get_type(block_type_id).is_solid

static func to_block_position(world_position: Vector3) -> Vector3i:
	return world_position.floor()

static func to_chunk_position(world_position: Vector3) -> Vector3i:
	return _to_chunk_position(to_block_position(world_position))

static func to_local_position(world_position: Vector3) -> Vector3i:
	return _to_local_position(to_block_position(world_position))

static func _to_chunk_position(block_position: Vector3i) -> Vector3i:
	var block_position_float = Vector3(block_position)
	var chunk_position = Vector3i(
		floori(block_position_float.x / ChunkData.CHUNK_SIZE),
		floori(block_position_float.y / ChunkData.CHUNK_SIZE),
		floori(block_position_float.z / ChunkData.CHUNK_SIZE)
	)
	return chunk_position

static func _to_local_position(block_position: Vector3i) -> Vector3i:
	var local_position = Vector3i(
		posmod(block_position.x, ChunkData.CHUNK_SIZE),
		posmod(block_position.y, ChunkData.CHUNK_SIZE),
		posmod(block_position.z, ChunkData.CHUNK_SIZE)
	)
	return local_position

func _ready() -> void:
	for x in range(WORLD_SIZE):
		for z in range(WORLD_SIZE):
			_build_chunk(x - floor(WORLD_SIZE / 2.0), z - floor(WORLD_SIZE / 2.0))
	world_built.emit(self)

func _build_chunk(x: int, z: int):
	var chunk = chunk_scene.instantiate() as Chunk
	chunk.mesh_built.connect(_on_chunk_mesh_built)
	chunk.collision_built.connect(_on_chunk_collision_built)
	chunk.chunk_position = Vector3i(x, 0, z)
	var chunk_data: ChunkData = ChunkData.new()
	chunk_data.fill_for_testing(chunk.chunk_position)
	chunk.set_chunk_data(chunk_data)
	chunks[chunk.chunk_position] = chunk
	add_child(chunk)
	chunk.global_position = Vector3(x, 0, z) * ChunkData.CHUNK_SIZE

func _on_chunk_mesh_built(time_us: int, vertices: int, faces: int):
	mesh_built.emit(time_us, vertices, faces)
	
func _on_chunk_collision_built(time_us: int):
	collision_built.emit(time_us)
