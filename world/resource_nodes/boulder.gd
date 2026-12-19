class_name Boulder extends Node3D
## The model and collision of one resource node, a child of its anchor's chunk node.
## Origin at the center of the model's base, half a block below the ground.

## Same layer as chunk.scn's StaticBody3D.
const COLLISION_LAYER: int = 1
const MODEL_ORIGIN: Vector3 = Vector3(1.0, 0.5, 1.0)

var anchor: Vector3i

## local_anchor: the anchor's position inside the chunk (the parent chunk node is at the chunk's origin).
func _init(world_anchor: Vector3i, local_anchor: Vector3i, block: BlockType) -> void:
	anchor = world_anchor
	name = "Boulder"
	position = Vector3(local_anchor) + MODEL_ORIGIN

	var mesh_instance: MeshInstance3D = MeshInstance3D.new()
	mesh_instance.mesh = BoulderMesher.mesh_boulder(block)
	mesh_instance.rotation.y = posmod(hash(world_anchor), 4) * PI / 2.0
	add_child(mesh_instance)

	var body: StaticBody3D = StaticBody3D.new()
	body.collision_layer = COLLISION_LAYER
	body.collision_mask = 0
	var shape: CollisionShape3D = CollisionShape3D.new()
	var box_shape: BoxShape3D = BoxShape3D.new()
	box_shape.size = Vector3(NodeFootprint.SIZE)
	shape.shape = box_shape
	shape.position = Vector3(NodeFootprint.SIZE) / 2.0 - MODEL_ORIGIN
	body.add_child(shape)
	add_child(body)
