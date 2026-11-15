class_name World extends Node3D

const WORLD_SIZE: int = 4

signal world_built(world: World)

signal mesh_built(time_us: int, vertices: int, faces: int)
signal collision_built(time_us: int)

@export var chunk_scene: PackedScene
@export var player_target_material: Material

var chunks: Dictionary[Vector3i, Chunk] = {}
var player_target_mesh: MeshInstance3D = MeshInstance3D.new()

func get_block(block_position: Vector3i):
	var chunk_position = _to_chunk_position(block_position)
	var chunk: Chunk = chunks.get(chunk_position)
	if chunk == null:
		return ChunkData.AIR_ID
	
	return chunk.chunk_data.get_block(_to_local_position(block_position))
	
	
func set_block(block_position: Vector3i, block_id: int):
	var chunk_position = _to_chunk_position(block_position)
	var chunk: Chunk = chunks.get(chunk_position)
	if chunk == null:
		printerr("Chunk at ", chunk_position, " is not loaded")
		return
	
	chunk.chunk_data.set_block(_to_local_position(block_position), block_id)
	chunk.is_dirty = true

func is_solid(block_position: Vector3i) -> bool:
	var block_type_id = get_block(block_position)
	return BlockRegistry.get_type(block_type_id).is_solid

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
			_build_chunk(x - WORLD_SIZE / 2, z - WORLD_SIZE / 2)
	world_built.emit(self)
	_init_player_target_mesh()

func _init_player_target_mesh() -> void:
	var arr_mesh = ArrayMesh.new()
	var arrays = []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = PackedVector3Array([
		Vector3(0, 0, 0),	
		Vector3(1, 0, 0),	

		Vector3(0, 0, 0),	
		Vector3(0, 1, 0),	
		
		Vector3(1, 1, 0),	
		Vector3(0, 1, 0),	

		Vector3(1, 1, 0),	
		Vector3(1, 0, 0),	

		Vector3(0, 0, 1),	
		Vector3(1, 0, 1),	

		Vector3(0, 0, 1),	
		Vector3(0, 1, 1),	
		
		Vector3(1, 1, 1),	
		Vector3(0, 1, 1),	

		Vector3(1, 1, 1),	
		Vector3(1, 0, 1),	

		Vector3(0, 0, 0),	
		Vector3(0, 0, 1),	

		Vector3(1, 0, 0),	
		Vector3(1, 0, 1),	

		Vector3(1, 1, 0),	
		Vector3(1, 1, 1),	

		Vector3(0, 1, 0),	
		Vector3(0, 1, 1),	
	])
	arr_mesh.add_surface_from_arrays(Mesh.PRIMITIVE_LINES, arrays)
	player_target_mesh.mesh = arr_mesh;
	player_target_mesh.top_level = true
	player_target_mesh.set_surface_override_material(0, player_target_material)
	player_target_mesh.hide()
	add_child(player_target_mesh)

func _build_chunk(x: int, z: int):
	var chunk = chunk_scene.instantiate() as Chunk
	chunk.global_position = Vector3(x, 0, z) * ChunkData.CHUNK_SIZE
	chunk.chunk_position = Vector3i(x, 0, z)
	chunks[chunk.chunk_position] = chunk
	add_child(chunk)
	chunk.mesh_built.connect(_on_chunk_mesh_built)
	chunk.collision_built.connect(_on_chunk_collision_built)

func _process(delta: float) -> void:
	pass

func _on_player_new_look_target(target: VoxelRaycast.Hit) -> void:
	player_target_mesh.hide()
	if target.no_hit:
		return
	player_target_mesh.global_position = target.position 
	player_target_mesh.show()
	
func _on_chunk_mesh_built(time_us: int, vertices: int, faces: int):
	mesh_built.emit(time_us, vertices, faces)
	
func _on_chunk_collision_built(time_us: int):
	collision_built.emit(time_us)
