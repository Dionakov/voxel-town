class_name Boulder extends Node3D
## The model and collision of one resource node, a child of its anchor's chunk node.
## For now a plain box over the footprint (11.3 replaces the mesh).

## Same layer as chunk.scn's StaticBody3D.
const COLLISION_LAYER: int = 1

var anchor: Vector3i

## local_anchor: the anchor's position inside the chunk (the parent chunk node is at the chunk's origin).
func _init(world_anchor: Vector3i, local_anchor: Vector3i) -> void:
	anchor = world_anchor
	name = "Boulder"
	position = Vector3(local_anchor) + Vector3(NodeFootprint.SIZE) / 2.0

	var mesh_instance: MeshInstance3D = MeshInstance3D.new()
	var box_mesh: BoxMesh = BoxMesh.new()
	box_mesh.size = Vector3(NodeFootprint.SIZE)
	var material: StandardMaterial3D = StandardMaterial3D.new()
	material.albedo_color = Color(1.0, 0.45, 0.1)
	box_mesh.material = material
	mesh_instance.mesh = box_mesh
	add_child(mesh_instance)

	var body: StaticBody3D = StaticBody3D.new()
	body.collision_layer = COLLISION_LAYER
	body.collision_mask = 0
	var shape: CollisionShape3D = CollisionShape3D.new()
	var box_shape: BoxShape3D = BoxShape3D.new()
	box_shape.size = Vector3(NodeFootprint.SIZE)
	shape.shape = box_shape
	body.add_child(shape)
	add_child(body)
