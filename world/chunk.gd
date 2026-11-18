@tool
class_name Chunk extends MeshInstance3D
## Displays a ChunkData: builds its mesh and collision.
## It never decides *what* the blocks are; whoever owns the chunk
## (World, ChunkLab, ...) hands it data with set_chunk_data().

signal mesh_built(time_us: int, vertices: int, faces: int)
signal collision_built(time_us: int)

var material: Material = load("res://world/chunk_material.tres")

#var culling_material: Material = ResourceLoader.load("res://world/culling_test_material.tres")

@export var chunk_position: Vector3i = Vector3i(0, 0, 0)

var chunk_data: ChunkData
## Set to true after editing chunk_data; the chunk rebuilds once, next frame.
var is_dirty: bool = false


func _ready() -> void:
	if chunk_data != null and is_inside_tree():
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

class BuildDuration:
	var mesh: int
	var collision: int

	@warning_ignore("shadowed_variable")
	func _init(mesh: int, collision: int):
		self.mesh = mesh
		self.collision = collision

func rebuild() -> BuildDuration:
	is_dirty = false
	if chunk_data == null:
		return BuildDuration.new(0, 0)

	var mesher = ChunkMesher.new(chunk_data)
	var call_duration = Utils.duration(func(): 
		return mesher.build_mesh()
	)
	mesh = call_duration.result as ArrayMesh
	if get_surface_override_material_count() > 0:
		set_surface_override_material(0, material)
	var mesh_build_duration = call_duration.us

	var vertices: int = mesher.get_vertex_count()
	var faces: int = mesher.quads
	mesh_built.emit(call_duration.us, vertices, faces)


	# Create collision shape
	call_duration = Utils.duration(func():
		return mesh.create_trimesh_shape()
	)
	$StaticBody3D/CollisionShape3D.shape = call_duration.result as ConcavePolygonShape3D
	var collision_build_duration = call_duration.us
	collision_built.emit(call_duration.us)

	#mesh.surface_set_material(0, culling_material)

	return BuildDuration.new(mesh_build_duration, collision_build_duration)
