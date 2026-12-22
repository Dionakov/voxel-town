class_name TargetBlockOutline extends MeshInstance3D
## Around the aimed block, or around the whole resource node it's part of.

@export var world: World
@export var material: Material = preload("res://player/targeting/outline_material.tres")
@export var size: Vector3 = Vector3.ONE

func _ready() -> void:
	mesh = OutlineMesh.build(size)
	top_level = true
	set_surface_override_material(0, material)
	hide()


func _on_block_interactor_target_changed(target: VoxelRaycast.Hit) -> void:
	hide()
	if target.no_hit:
		return
	var node_anchor: Variant = world.find_node_anchor(target.position)
	global_position = target.position if node_anchor == null else node_anchor
	scale = Vector3.ONE if node_anchor == null else Vector3(NodeFootprint.SIZE)
	show()
