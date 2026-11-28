@tool
class_name Chunk extends MeshInstance3D

var material: Material = load("res://world/chunk_material.tres")

#var culling_material: Material = ResourceLoader.load("res://world/culling_test_material.tres")

## Main thread only. Builds the arrays too; the World builds them on workers and calls apply_arrays().
func rebuild(chunk_data: ChunkData) -> void:
	apply_arrays(ChunkMesher.new(chunk_data).build_arrays())

## Main thread only: creates the mesh and the collision shape from arrays built by ChunkMesher.
## (mesh.create_trimesh_shape() would read the mesh back from the RenderingServer, a call that
## waits for the main thread: from a worker, that's a deadlock when the main thread waits for it.)
func apply_arrays(arrays: Array) -> void:
	mesh = ChunkMesher.arrays_to_mesh(arrays)

	if get_surface_override_material_count() > 0:
		set_surface_override_material(0, material)

	# The mesh isn't indexed: every 3 vertices are already one collision triangle.
	var shape: ConcavePolygonShape3D = ConcavePolygonShape3D.new()
	if not arrays.is_empty():
		shape.set_faces(arrays[Mesh.ARRAY_VERTEX])
	$StaticBody3D/CollisionShape3D.shape = shape
	#mesh.surface_set_material(0, culling_material)
