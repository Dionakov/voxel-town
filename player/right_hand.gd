class_name RightHand extends MeshInstance3D

const HAND_MESH: Mesh = preload("res://player/hand_mesh.tres")

@export var player: Player

func on_inventory_selected_slot_changed(_old: int, _new: int) -> void:
	var selected_item: ItemDefinition = player.selected_item()
	if not selected_item:
		mesh = HAND_MESH
		return

	if not selected_item.mesh:
		mesh = null
		return

	mesh = selected_item.mesh
