class_name BreakCrack extends MeshInstance3D

var shader_material: ShaderMaterial

func _ready() -> void:
	top_level = true
	shader_material = (mesh as BoxMesh).material as ShaderMaterial
	hide()

@warning_ignore("shadowed_variable_base_class")
func _on_player_block_breaker_progress_changed(position: Vector3i, progress: float) -> void:
	visible = progress > 0.0
	shader_material.set_shader_parameter("progress", progress)
	global_position = Vector3(position) + Vector3(0.5, 0.5, 0.5)
