extends RigidBody3D

@export var radius: float = 0.3

@export_group("Controls")
@export var jump_speed: float = 5.0        # upward speed given by a jump, in m/s
@export var speed: float = 3.0

func _physics_process(_delta: float) -> void:
	# The Water node owns the wave clock and the CPU copy of the wave math.
	_apply_player_input()

func _apply_player_input() -> void:
	# x: left/right, y: forward/back (forward is negative, like screen coordinates)
	var input_direction: Vector2 = Input.get_vector("move_left", "move_right", "move_forward", "move_back")

	# Move relative to where the camera looks, ignoring its up/down tilt,
	# so "forward" is always "away from the camera" along the water.
	var camera: Camera3D = get_viewport().get_camera_3d()
	var camera_forward: Vector3 = -camera.global_basis.z
	camera_forward.y = 0.0
	camera_forward = camera_forward.normalized()
	var camera_right: Vector3 = camera.global_basis.x
	camera_right.y = 0.0
	camera_right = camera_right.normalized()
	var move_direction: Vector3 = camera_right * input_direction.x - camera_forward * input_direction.y

	apply_central_force(move_direction * speed * mass)

	# Jump only from the water, so you can't jump again in mid-air.
	if Input.is_action_just_pressed("jump"):
		# Set the upward speed directly (impulse = mass x change in speed),
		# so a jump is the same height whether the ball was bobbing up or down.
		var speed_change: float = jump_speed - linear_velocity.y
		apply_central_impulse(Vector3.UP * speed_change * mass)
