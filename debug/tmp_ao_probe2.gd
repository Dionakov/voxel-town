extends Node3D

const LAB: PackedScene = preload("res://world/chunk_lab.scn")
const SHAPE: ChunkLab.TestShape = ChunkLab.TestShape.BORDER_CROSSING

func _ready() -> void:
	var lab: ChunkLab = LAB.instantiate() as ChunkLab
	lab.get_node("Ball").free()
	lab.get_node("ThirdPersonCamera").free()
	add_child(lab)
	lab.test_shape = SHAPE
	var mat: ShaderMaterial = load("res://world/chunk_material.tres") as ShaderMaterial

	var cam: Camera3D = Camera3D.new()
	add_child(cam)
	var center: Vector3 = lab.chunk.global_position + Vector3(16, 1, 12)
	cam.position = center + Vector3(-2, 14, 10)
	cam.look_at(center)
	cam.make_current()
