class_name TargetBlockOutline extends MeshInstance3D

@export var material: Material = preload("res://player/targeting/outline_material.tres")
@export var size: Vector3 = Vector3.ONE

func _ready() -> void:
	mesh = OutlineMesh.build(size)
	top_level = true
	set_surface_override_material(0, material)
	hide()


func _on_player_new_look_target(target: VoxelRaycast.Hit) -> void:
	hide()
	if target.no_hit:
		return
	global_position = target.position 
	show()
