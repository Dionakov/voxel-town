class_name World extends Node3D

const WORLD_SIZE: int = 8
const WORLD_HEIGHT: int = 8

signal world_built(world: World)

signal mesh_built(time_us: int, vertices: int, faces: int)
signal collision_built(time_us: int)

@export var chunk_scene: PackedScene
@export var terrain_seed: int = 0

var chunks: Dictionary[Vector3i, Chunk] = {}
var terrain_generator: TerrainGenerator

## Returns air outside the loaded chunks.
func get_block(block_position: Vector3i) -> int:
	var chunk: Chunk = chunks.get(block_to_chunk_position(block_position))
	if chunk == null:
		return ChunkData.AIR_ID

	return chunk.chunk_data.get_block(block_to_local_position(block_position))


## Returns false (and changes nothing) if the block's chunk isn't loaded.
## That's normal gameplay (e.g. building above the world), not an error.
func set_block(block_position: Vector3i, block_id: int) -> bool:
	var chunk_position = block_to_chunk_position(block_position)
	var chunk: Chunk = chunks.get(chunk_position)
	if chunk == null:
		return false

	var local_position: Vector3i = block_to_local_position(block_position)
	chunk.chunk_data.set_block(local_position, block_id)
	chunk.is_dirty = true

	# Also rebuild potential neighbors
	for local_position_axis_index in 3:
		var local_position_axis: int = local_position[local_position_axis_index]
		var neighbor_chunk_position: Vector3i = chunk_position
		var neighbor_local_position = local_position
		if local_position_axis == 0:
			neighbor_chunk_position[local_position_axis_index] -= 1
			neighbor_local_position[local_position_axis_index] = ChunkData.DATA_SIZE - ChunkData.PAD_SIZE - 1
		elif local_position_axis == ChunkData.CHUNK_SIZE - 1:
			neighbor_chunk_position[local_position_axis_index] += 1
			neighbor_local_position[local_position_axis_index] = -ChunkData.PAD_SIZE
		if not neighbor_chunk_position == chunk_position and chunks[neighbor_chunk_position]:
			chunks[neighbor_chunk_position].chunk_data.set_block(neighbor_local_position, block_id)
			chunks[neighbor_chunk_position].is_dirty = true
	
	return true

func is_solid(block_position: Vector3i) -> bool:
	var block_type_id: int = get_block(block_position)
	return BlockRegistry.get_type(block_type_id).is_solid

static func to_block_position(world_position: Vector3) -> Vector3i:
	return Vector3i(world_position.floor())

static func to_chunk_position(world_position: Vector3) -> Vector3i:
	return block_to_chunk_position(to_block_position(world_position))

static func to_local_position(world_position: Vector3) -> Vector3i:
	return block_to_local_position(to_block_position(world_position))

static func block_to_chunk_position(block_position: Vector3i) -> Vector3i:
	var block_position_float: Vector3 = Vector3(block_position)
	var chunk_position = Vector3i(
		floori(block_position_float.x / ChunkData.CHUNK_SIZE),
		floori(block_position_float.y / ChunkData.CHUNK_SIZE),
		floori(block_position_float.z / ChunkData.CHUNK_SIZE)
	)
	return chunk_position

static func block_to_local_position(block_position: Vector3i) -> Vector3i:
	var local_position: Vector3i = Vector3i(
		posmod(block_position.x, ChunkData.CHUNK_SIZE),
		posmod(block_position.y, ChunkData.CHUNK_SIZE),
		posmod(block_position.z, ChunkData.CHUNK_SIZE)
	)
	return local_position


func _ready() -> void:
	terrain_generator = TerrainGenerator.new(terrain_seed)
	var duration = Utils.duration(func():
		var half_size: int = floori(WORLD_SIZE / 2.0)
		for x: int in WORLD_SIZE:
			for z: int in WORLD_SIZE:
				for y: int in WORLD_HEIGHT:
					# x and z can go negative, but y starts at 0
					_build_chunk(x - half_size, y, z - half_size)
	).us

	print("World built in %.2fms" % (duration / 1000.0))
	
	world_built.emit(self)

func _build_chunk(x: int, y: int, z: int) -> void:
	var chunk: Chunk = chunk_scene.instantiate() as Chunk
	chunk.mesh_built.connect(_on_chunk_mesh_built)
	chunk.collision_built.connect(_on_chunk_collision_built)
	chunk.chunk_position = Vector3i(x, y, z)
	var chunk_data: ChunkData = terrain_generator.generate(chunk.chunk_position)
	chunk.set_chunk_data(chunk_data)
	
	chunks[chunk.chunk_position] = chunk
	add_child(chunk)
	chunk.global_position = Vector3(x, y, z) * ChunkData.CHUNK_SIZE

func _on_chunk_mesh_built(time_us: int, vertices: int, faces: int) -> void:
	mesh_built.emit(time_us, vertices, faces)

func _on_chunk_collision_built(time_us: int) -> void:
	collision_built.emit(time_us)
