class_name ThirdPersonCamera
extends Node3D
## Follows a target and orbits around it with the mouse.
## Scene layout: ThirdPersonCamera (this) > SpringArm3D > Camera3D
## This node sits on the target and rotates; the SpringArm3D holds the camera
## at a distance behind it and pulls it closer if something is in the way.
## Esc releases the mouse, clicking the game window captures it again.

@export var target: Node3D
@export var mouse_sensitivity: float = 0.003   # radians turned per pixel of mouse movement
@export var lowest_angle_degrees: float = -70.0  # looking down from above
@export var highest_angle_degrees: float = 15.0  # looking up from below
@export var follow_smoothing: float = 12.0  # higher = camera sticks closer to the target

var horizontal_angle: float = 0.0  # left/right turn (yaw), in radians
var vertical_angle: float = deg_to_rad(-20.0)  # up/down tilt (pitch), in radians

@onready var spring_arm: SpringArm3D = $SpringArm3D


func _ready() -> void:
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	# The spring arm must not "hit" the ball it is orbiting, or the camera
	# would snap right onto it.
	if target is CollisionObject3D:
		spring_arm.add_excluded_object((target as CollisionObject3D).get_rid())
	global_position = target.global_position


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
	elif event is InputEventMouseButton and event.is_pressed():
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED


func _process(delta: float) -> void:
	# Move smoothly toward the target. The ball moves in physics steps, so
	# smoothing also hides small jitter. "1 - exp(...)" keeps the smoothing
	# the same at any frame rate.
	var follow_amount: float = 1.0 - exp(-follow_smoothing * delta)
	global_position = global_position.lerp(target.get_global_transform_interpolated().origin, follow_amount)
	# Only rotate from our own angles: the ball's own spin is ignored because
	# this node is not a child of the ball.
	rotation = Vector3(vertical_angle, horizontal_angle, 0.0)
