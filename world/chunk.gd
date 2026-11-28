@tool
class_name Chunk extends MeshInstance3D

var material: Material = load("res://world/chunk_material.tres")

#var culling_material: Material = ResourceLoader.load("res://world/culling_test_material.tres")

func rebuild(chunk_data: ChunkData) -> void:
	var mesher = ChunkMesher.new(chunk_data)
	mesh = mesher.build_mesh()

	if get_surface_override_material_count() > 0:
		set_surface_override_material(0, material)

	$StaticBody3D/CollisionShape3D.shape = mesh.create_trimesh_shape()
	#mesh.surface_set_material(0, culling_material)
