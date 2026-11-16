class_name BlockOutline extends MeshInstance3D

@export var player_target_material: Material

func _ready() -> void:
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
	mesh = arr_mesh;
	top_level = true
	set_surface_override_material(0, player_target_material)
	hide()


func _on_player_new_look_target(target: VoxelRaycast.Hit) -> void:
	hide()
	if target.no_hit:
		return
	global_position = target.position 
	show()
	
