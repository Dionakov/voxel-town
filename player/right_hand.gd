class_name RightHand extends MeshInstance3D

const HAND_MESH: Mesh = preload("res://player/hand_mesh.tres")

@export var player: Player
@export var block_interactor: BlockInteractor

const SWING_OFFSET := Vector3(-0.1, 0.0, -0.1)
const SWING_ROLL_DEGREES := -10.0
const SWING_HALF_DURATION := 0.125
const RETURN_DURATION := 0.08
const BLOCK_SCALE := 0.35

var _swing: Tween
var _rest_position: Vector3
var _rest_rotation_degrees: Vector3

func _ready() -> void:
	# Remember the pose set in the scene so every swing starts and ends there.
	_rest_position = position
	_rest_rotation_degrees = rotation_degrees

func _process(_delta: float) -> void:
	if block_interactor.is_breaking:
		# Start a new swing each time the previous one finishes, as long as the button is held.
		if not _swing or not _swing.is_running():
			_start_swing()
	elif _swing and _swing.is_running():
		_return_to_rest()

func _start_swing() -> void:
	var swung_position: Vector3 = _rest_position + SWING_OFFSET
	var swung_rotation: Vector3 = _rest_rotation_degrees + Vector3(0.0, 0.0, SWING_ROLL_DEGREES)
	_swing = create_tween().set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_SINE)
	_swing.tween_property(self, "position", swung_position, SWING_HALF_DURATION)
	_swing.parallel().tween_property(self, "rotation_degrees", swung_rotation, SWING_HALF_DURATION)
	_swing.tween_property(self, "position", _rest_position, SWING_HALF_DURATION)
	_swing.parallel().tween_property(self, "rotation_degrees", _rest_rotation_degrees, SWING_HALF_DURATION)

func _return_to_rest() -> void:
	# Button released mid-swing: go back to rest quickly instead of snapping.
	_swing.kill()
	_swing = create_tween().set_ease(Tween.EASE_OUT)
	_swing.tween_property(self, "position", _rest_position, RETURN_DURATION)
	_swing.parallel().tween_property(self, "rotation_degrees", _rest_rotation_degrees, RETURN_DURATION)

func on_inventory_selected_slot_changed(_old: int, _new: int) -> void:
	var selected_item: ItemDefinition = player.selected_item()
	scale = Vector3.ONE * (BLOCK_SCALE if selected_item and selected_item.block else 1.0)
	if not selected_item:
		mesh = HAND_MESH
	elif not selected_item.mesh:
		mesh = null
	else:
		mesh = selected_item.mesh
	_use_viewmodel_materials()

func _use_viewmodel_materials() -> void:
	if not mesh:
		return
	for surface: int in mesh.get_surface_count():
		set_surface_override_material(surface, ViewmodelMaterials.for_material(mesh.surface_get_material(surface)))
