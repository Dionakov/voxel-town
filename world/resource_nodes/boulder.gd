class_name Boulder extends Node3D
## The model and collision of one resource node, a child of its anchor's chunk node.
## Origin at the center of the model's base, half a block below the ground.

## Same layer as chunk.scn's StaticBody3D.
const COLLISION_LAYER: int = 1
const MODEL_ORIGIN: Vector3 = Vector3(1.0, 0.5, 1.0)

## Mining shakes the model by up to this much, more as the cycle nears its end.
const MIN_SHAKE: float = 0.003
const MAX_SHAKE: float = 0.015
const POP_SCALE: float = 1.06
const POP_SECONDS: float = 0.12

var anchor: Vector3i
## Shaken and scaled alone: the collision never moves.
var _model: MeshInstance3D
var _pop: Tween

## local_anchor: the anchor's position inside the chunk (the parent chunk node is at the chunk's origin).
func _init(world_anchor: Vector3i, local_anchor: Vector3i, block: BlockType) -> void:
	anchor = world_anchor
	name = "Boulder"
	position = Vector3(local_anchor) + MODEL_ORIGIN

	_model = MeshInstance3D.new()
	_model.mesh = BoulderMesher.mesh_boulder(block)
	_model.rotation.y = posmod(hash(world_anchor), 4) * PI / 2.0
	# Interpolation would smooth the shake away.
	_model.physics_interpolation_mode = Node.PHYSICS_INTERPOLATION_MODE_OFF
	add_child(_model)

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

## ratio: how far the mining cycle is, 0..1. 0 puts the model back in place.
func set_mining_progress(ratio: float) -> void:
	if ratio <= 0.0:
		_model.position = Vector3.ZERO
		return
	var direction: Vector3 = Vector3(randf_range(-1.0, 1.0), randf_range(-1.0, 1.0), randf_range(-1.0, 1.0))
	_model.position = direction * lerpf(MIN_SHAKE, MAX_SHAKE, ratio)

## A quick punch when a mining cycle gives its ore.
func pop() -> void:
	if _pop:
		_pop.kill()
	_model.scale = Vector3.ONE * POP_SCALE
	_pop = create_tween()
	_pop.tween_property(_model, "scale", Vector3.ONE, POP_SECONDS)
