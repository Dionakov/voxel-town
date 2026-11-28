class_name World extends Node3D

const WORLD_HEIGHT: int = 8

signal loading
signal loaded(world: World)

@export var load_radius: int = 8:
	set(value):
		load_radius = value
		if is_node_ready():
			$WorldEnvironment.environment.fog_depth_end = (value + 1) * ChunkData.CHUNK_SIZE * 0.95
			$WorldEnvironment.environment.fog_depth_begin = $WorldEnvironment.environment.fog_depth_end * 0.8
@export var preload_radius_delta: int = 1
@export var unload_radius_delta: int = 2 
@export var terrain_seed: int = 0
@export var player: Player
@export var respawn_position: Vector3i = Vector3i(0, 0, 0)

var is_loading: bool:
	set(value):
		if value == is_loading:
			return

		is_loading = value
		if value:
			loading.emit()
		else:
			loaded.emit(self)
var chunks: Dictionary[Vector3i, ChunkEntry] = {}
var chunk_queue: ChunkQueue
var terrain_generator: TerrainGenerator
var _preload_radius: int
var _unload_radius: int

func _init() -> void:
	terrain_generator = TerrainGenerator.new(terrain_seed)
	chunk_queue = ChunkQueue.new()

func _ready() -> void:
	load_radius = load_radius
	_preload_radius = load_radius + preload_radius_delta
	_unload_radius = _preload_radius + unload_radius_delta
	respawn_position.y = 1 + terrain_generator.get_surface_height(respawn_position.x, respawn_position.z)
	_build_initial(respawn_position)
	player.respawn(respawn_position)

static func to_block_position(world_position: Vector3) -> Vector3i:
	return Vector3i(world_position.floor())

static func to_chunk_position(world_position: Vector3) -> Vector3i:
	return _block_to_chunk_position(to_block_position(world_position))

static func to_local_position(world_position: Vector3) -> Vector3i:
	return _block_to_local_position(to_block_position(world_position))

static func _block_to_chunk_position(block_position: Vector3i) -> Vector3i:
	return Vector3i((Vector3(block_position) / ChunkData.CHUNK_SIZE).floor())

static func _block_to_local_position(block_position: Vector3i) -> Vector3i:
	return Vector3i(
		posmod(block_position.x, ChunkData.CHUNK_SIZE),
		posmod(block_position.y, ChunkData.CHUNK_SIZE),
		posmod(block_position.z, ChunkData.CHUNK_SIZE)
	)

func get_chunk_jobs_count() -> int:
	return chunk_queue.pending_jobs.size()

func get_biome(block_position: Vector3i) -> BiomeDefinition:
	return terrain_generator.get_biome(block_position.x, block_position.z)

## Returns air outside the loaded chunks.
func get_block(block_position: Vector3i) -> int:
	var chunk: ChunkEntry = chunks.get(_block_to_chunk_position(block_position))
	if chunk == null or not chunk.is_ready():
		return ChunkData.AIR_ID

	return chunk.data.get_block(_block_to_local_position(block_position))


## Returns false (and changes nothing) if the block's chunk isn't loaded.
## That's normal gameplay (e.g. building above the world), not an error.
func set_block(block_position: Vector3i, block_id: int) -> bool:
	var chunk_position = _block_to_chunk_position(block_position)
	var chunk: ChunkEntry = chunks.get(chunk_position)
	if chunk == null:
		return false

	var local_position: Vector3i = _block_to_local_position(block_position)
	chunk.set_block(local_position, block_id)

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
			chunks[neighbor_chunk_position].set_block(neighbor_local_position, block_id)
	
	return true


func is_solid(block_position: Vector3i) -> bool:
	var block_type_id: int = get_block(block_position)
	return BlockRegistry.get_type(block_type_id).is_solid

func _build_initial(center: Vector3i) -> void:
	center = _block_to_chunk_position(center)
	is_loading = true
	var chunks_to_load: Array[ChunkEntry] = []
	for chunk_position in _get_chunks_in_range(center, _preload_radius):
		var chunk: ChunkEntry = ChunkEntry.new(chunk_position)
		chunks.set(chunk_position, chunk)
		chunks_to_load.append(chunk)

	chunks_to_load.sort_custom(func(a, b): 
		var a_pos = a.position
		a_pos.y = 0
		var b_pos = b.position
		b_pos.y = 0
		return a_pos.distance_squared_to(center) < b_pos.distance_squared_to(center)
	)
	for chunk_to_load in chunks_to_load:
		chunk_queue.generate_and_mesh_chunk(chunk_to_load, terrain_generator)
	
func _get_chunks_in_range(center: Vector3i, radius: float) -> Array[Vector3i]:
	var chunks_in_range: Array[Vector3i] = []
	for x: int in range(center.x - radius, center.x + radius + 1):
		for z: int in range(center.z - radius, center.z + radius + 1):
			if not _is_chunk_in_range(Vector3i(x, 0, z), center, radius):
				continue
			for y: int in WORLD_HEIGHT:
				chunks_in_range.append(Vector3i(x, y, z))
	return chunks_in_range

func _get_chunks_out_of_range(center: Vector3i, radius: float) -> Array[Vector3i]:
	var chunks_out_of_range: Array[Vector3i] = []
	for chunk in chunks:
		if _is_chunk_in_range(chunk, center, radius):
			continue
		chunks_out_of_range.append(chunk)
	return chunks_out_of_range

func _process(delta: float) -> void:
	var completed_jobs = chunk_queue.get_completed(delta)
	for job in completed_jobs:
		if not chunks.has(job.chunk.position):
			# Chunk was unloaded during job, discard result
			continue
		
		match job:
			var generate_job when generate_job is ChunkJob.Generate:
				_on_chunk_generated(generate_job.chunk, generate_job.result)
			var mesh_job when mesh_job is ChunkJob.MeshNode:
				_on_chunk_meshed(mesh_job.chunk, mesh_job.result)
			var generate_and_mesh_job when generate_and_mesh_job is ChunkJob.GenerateAndMesh:
				var chunk_entry: ChunkEntry = generate_and_mesh_job.result as ChunkEntry
				_on_chunk_generated(chunk_entry, chunk_entry.data)
				_on_chunk_meshed(chunk_entry, chunk_entry.node)
	
	for chunk: ChunkEntry in chunks.values():
		if chunk.is_dirty:
			chunk_queue.mesh_chunk(chunk, true)

func _physics_process(_delta: float) -> void:
	if is_loading and _is_ready_for_player():
		is_loading = false
		
func _is_ready_for_player() -> bool:
	var player_chunk_position = to_chunk_position(player.position)
	if not _is_chunk_ready(player_chunk_position):
		return false
	if _is_bottom_chunk(player_chunk_position):
		return true
	
	return _is_chunk_ready(player_chunk_position + Vector3i.DOWN)

func _is_chunk_ready(chunk_position: Vector3i) -> bool:
	var chunk = chunks.get(chunk_position)
	return chunk and chunk.is_ready()

func _is_bottom_chunk(chunk_position: Vector3i) -> bool:
	return chunk_position.y == 0

static func _is_chunk_in_range(chunk_position: Vector3i, center: Vector3i, radius: float) -> bool:
	var dx = chunk_position.x - center.x
	var dz = chunk_position.z - center.z

	return dx * dx + dz * dz <= radius * radius

func _is_chunk_in_view(chunk_position: Vector3i, player_chunk_position: Vector3i) -> bool:
	return _is_chunk_in_range(chunk_position, player_chunk_position, load_radius)

func _is_chunk_in_preload_range(chunk_position: Vector3i, player_chunk_position: Vector3i) -> bool:
	return _is_chunk_in_range(chunk_position, player_chunk_position, _preload_radius)

func _is_chunk_in_unload_range(chunk_position: Vector3i, player_chunk_position: Vector3i) -> bool:
	return not _is_chunk_in_range(chunk_position, player_chunk_position, _unload_radius)

func _load_chunks(center: Vector3i) -> void:
	var chunks_to_mesh: Array[ChunkEntry] = []
	for chunk_position in _get_chunks_in_range(center, _preload_radius):
		if not chunks.has(chunk_position):
			var chunk: ChunkEntry = ChunkEntry.new(chunk_position)
			chunks.set(chunk_position, chunk)
			chunk_queue.generate_chunk(chunk, terrain_generator)
		elif _is_chunk_in_view(chunk_position, center):
			var chunk: ChunkEntry = chunks.get(chunk_position)
			if chunk.is_generated():
				chunks_to_mesh.append(chunk)

	chunks_to_mesh.sort_custom(func(a: ChunkEntry, b: ChunkEntry): return (a.position - center).length() < (b.position - center).length())
	for chunk in chunks_to_mesh:
		chunk_queue.mesh_chunk(chunk)

func _unload_chunks(center: Vector3i) -> void:
	for chunk_position in _get_chunks_out_of_range(center, _unload_radius):
		var chunk = chunks.get(chunk_position)
		if chunk:
			chunk.unload()
			chunks.erase(chunk_position)

func _on_chunk_generated(chunk: ChunkEntry, chunk_data: ChunkData) -> void:
	chunks.set(chunk.position, chunk)
	chunk.generated(chunk_data)

func _on_chunk_meshed(chunk: ChunkEntry, chunk_node: Chunk) -> void:
	if not chunk_node:
		return
	
	chunks.set(chunk.position, chunk)
	add_child(chunk_node)
	chunk.meshed(chunk_node)

func _on_player_chunk_position_changed(old: Vector3i, new: Vector3i) -> void:
	if new.y < -20:
		player.respawn(respawn_position)
		return
		
	if old.x == new.x and old.z == new.z:
		return

	if not _is_ready_for_player():
		is_loading = true
		
	_load_chunks(new)
	_unload_chunks(new)
	
func _input(event: InputEvent) -> void:
	if event.is_action_pressed("debug_rebuild_chunk"):
		var generated_chunks = chunks.values().filter(func(chunk): return chunk.data != null).size()
		var meshed_chunks = chunks.values().filter(func(chunk): return chunk.node != null).size()
		var total_chunks = chunks.values().size()

		print("Generated chunks: ", generated_chunks)
		print("Meshed chunks: ", meshed_chunks)
		print("Total chunks: ", total_chunks)
		print("Pending jobs: ", chunk_queue.pending_jobs.size())
