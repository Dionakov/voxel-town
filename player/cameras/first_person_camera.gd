class_name FirstPersonCamera
extends Node3D

@export var target: Node3D
@export var mouse_sensitivity: float = 0.003   # radians turned per pixel of mouse movement
@export var lowest_angle_degrees: float = -89.0
@export var highest_angle_degrees: float = 89.0
@export var fov: float = 75
@export var sprint_fov: float = 85
@export var fov_transition_speed: float = 80

var horizontal_angle: float = 0.0  # left/right turn (yaw), in radians
var vertical_angle: float = 0.0  # up/down tilt (pitch), in radians

var _target_fov: float

func _ready() -> void:
	_target_fov = fov
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	$Camera3D.fov = _target_fov
	global_position = target.global_position

## For the save: plain data.
func export_data() -> Dictionary:
	return {"horizontal_angle": horizontal_angle, "vertical_angle": vertical_angle}

func import_data(data: Dictionary) -> void:
	horizontal_angle = float(data.get("horizontal_angle", 0.0))
	vertical_angle = float(data.get("vertical_angle", 0.0))

func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		# screen_relative: real mouse movement, unaffected by window scaling
		var mouse_movement: Vector2 = (event as InputEventMouseMotion).screen_relative
		horizontal_angle -= mouse_movement.x * mouse_sensitivity
		vertical_angle -= mouse_movement.y * mouse_sensitivity
		vertical_angle = clampf(vertical_angle,
				deg_to_rad(lowest_angle_degrees), deg_to_rad(highest_angle_degrees))
	elif event.is_action_pressed("ui_cancel"):
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	elif event is InputEventMouseButton and event.is_pressed() and Input.mouse_mode == Input.MOUSE_MODE_VISIBLE:
		# Clicks on UI (the open bag) never get here: the GUI takes them first.
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
		# This click only grabs the mouse: don't let the player see it as a break or place
		Input.action_release("break_block")
		Input.action_release("place_block")

func _process(delta: float) -> void:
	global_position = target.get_global_transform_interpolated().origin
	rotation = Vector3(vertical_angle, horizontal_angle, 0.0)
	$Camera3D.fov = move_toward($Camera3D.fov, _target_fov, fov_transition_speed * delta)


func _on_player_sprint_start() -> void:
	_target_fov = sprint_fov


func _on_player_sprint_end() -> void:
	_target_fov = fov
