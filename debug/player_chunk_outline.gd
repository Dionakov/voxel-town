class_name PlayerChunkOutline extends MeshInstance3D

@export var material: Material = preload("res://player/targeting/outline_material.tres")
@export var size: Vector3 = Vector3.ONE * ChunkData.CHUNK_SIZE
@export var player: Node3D

func _ready() -> void:
	mesh = OutlineMesh.build(size)
	top_level = true
	set_surface_override_material(0, material)
	hide()

## Follows the player's chunk itself: respawns and teleports don't emit chunk_position_changed.
func _process(_delta: float) -> void:
	if visible and player:
		global_position = Vector3(WorldCoords.world_to_chunk(player.global_position)) * size

func _input(event: InputEvent) -> void:
	if event.is_action_pressed("debug_toggle_chunk_outline"):
		visible = not visible
