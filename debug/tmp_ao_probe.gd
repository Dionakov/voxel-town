extends Node3D

const LAB: PackedScene = preload("res://world/chunk_lab.scn")

func _ready() -> void:
	var lab: ChunkLab = LAB.instantiate() as ChunkLab
	add_child(lab)
	lab.get_node("Ball").queue_free()
	lab.get_node("ThirdPersonCamera").queue_free()
	lab.test_shape = ChunkLab.TestShape.ONE_BLOCK_ON_FLOOR
	var mat: ShaderMaterial = (load("res://world/chunk_material.tres") as ShaderMaterial)
	mat.set_shader_parameter("show_ao_only", true)
	mat.set_shader_parameter("ao_light_affect", 1.0)
	var cam: Camera3D = Camera3D.new()
	add_child(cam)
	cam.position = Vector3(8, 9, 14)
	cam.look_at(Vector3(8, 1, 8))
	cam.make_current()
