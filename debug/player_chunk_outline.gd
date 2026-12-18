class_name PlayerChunkOutline extends MeshInstance3D

@export var material: Material = preload("res://player/targeting/outline_material.tres")
@export var size: Vector3 = Vector3.ONE * ChunkData.CHUNK_SIZE

func _ready() -> void:
	mesh = OutlineMesh.build(size)
	top_level = true
	set_surface_override_material(0, material)
	hide()

func _on_player_chunk_position_changed(_old: Vector3i, new: Vector3i) -> void:
	global_position = Vector3(new) * size

func _input(event: InputEvent) -> void:
	if event.is_action_pressed("debug_toggle_chunk_outline"):
		visible = not visible
