@tool
class_name Chunk extends MeshInstance3D
## Displays a ChunkData: builds its mesh and collision.
## It never decides *what* the blocks are; whoever owns the chunk
## (World, ChunkLab, ...) hands it data with set_chunk_data().

signal mesh_built(time_us: int, vertices: int, faces: int)
signal collision_built(time_us: int)

#var culling_material: Material = ResourceLoader.load("res://world/culling_test_material.tres")

@export var chunk_position: Vector3i = Vector3i(0, 0, 0)

var chunk_data: ChunkData
## Set to true after editing chunk_data; the chunk rebuilds once, next frame.
var is_dirty: bool = false


func _ready() -> void:
	if chunk_data != null:
		rebuild()


func _process(_delta: float) -> void:
	if is_dirty:
		rebuild()


## Replaces the chunk's data and rebuilds right away
## (or in _ready(), if the chunk isn't in the tree yet).
func set_chunk_data(new_chunk_data: ChunkData) -> void:
	chunk_data = new_chunk_data
	if is_inside_tree():
		rebuild()


func rebuild() -> void:
	is_dirty = false
	if chunk_data == null:
		return

	var start_time: int = Time.get_ticks_usec()
	var mesher: ChunkMesher = ChunkMesher.new(chunk_data)
	mesh = mesher.build_mesh()
	var duration: int = Time.get_ticks_usec() - start_time

	var vertices: int = mesher.get_vertex_count()
	var faces: int = mesher.quads
	mesh_built.emit(duration, vertices, faces)

	start_time = Time.get_ticks_usec()

	# Create collision shape
	var collision_shape: ConcavePolygonShape3D = mesh.create_trimesh_shape()
	$StaticBody3D/CollisionShape3D.shape = collision_shape
	duration = Time.get_ticks_usec() - start_time
	collision_built.emit(duration)

	#mesh.surface_set_material(0, culling_material)
