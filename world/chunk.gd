@tool
class_name Chunk extends MeshInstance3D
## Displays a ChunkData: builds its mesh and collision.
## It never decides *what* the blocks are; whoever owns the chunk
## (World, ChunkLab, ...) hands it data with set_chunk_data().

signal mesh_built(time_us: int, vertices: int, faces: int)
signal collision_built(time_us: int)

var material: Material = load("res://world/chunk_material.tres")

#var culling_material: Material = ResourceLoader.load("res://world/culling_test_material.tres")

class BuildDuration:
	var mesh: int
	var collision: int

	@warning_ignore("shadowed_variable")
	func _init(mesh: int, collision: int):
		self.mesh = mesh
		self.collision = collision

func rebuild(chunk_data: ChunkData) -> BuildDuration:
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
