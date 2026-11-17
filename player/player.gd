class_name Player extends CharacterBody3D

signal new_selected_block(block_type: int)
signal new_look_target(target: VoxelRaycast.Hit)
signal is_on_floor_changed(is_on_floor: bool)
signal sprint_start
signal sprint_end

@export var jump_height: float = 1.25
@export var gravity: float = 30
@export var walk_speed: float = 4.3
@export var sprint_speed_relative: float = 1.3
@export var ground_acceleration: float = 30
@export var air_acceleration: float = 15
@export var flight_vertical_speed: float = 4.3
@export var reach: float = 5.0
@export var late_jump_seconds: float = 0.1
@export var early_jump_seconds: float = 0.1
@export var respawn_position: Vector3 = Vector3(0, 100, 0)
@export var first_person_camera: FirstPersonCamera

var _world: World
var _looking_at: VoxelRaycast.Hit = VoxelRaycast.Hit.build_no_hit()
var _selected_block: int
var _previous_is_on_floor: bool = false
var _is_fly_mode: bool = false
var _is_sprinting: bool = false

var camera: Camera3D

func _ready() -> void:
	$LateJumpTimer.wait_time = late_jump_seconds
	$EarlyJumpTimer.wait_time = early_jump_seconds
	_select_block(ChunkData.STONE_ID)
	camera = first_person_camera.find_child("Camera3D")

func _jump_velocity() -> float:
	return sqrt(2 * gravity * jump_height)

func _physics_process(delta: float) -> void:
	# Look direction raycast
	var new_looking_at: VoxelRaycast.Hit = VoxelRaycast.raycast(camera.global_position, -camera.global_basis.z, reach, func(hit_position: Vector3i) -> bool:
		return _world.is_solid(hit_position) if _world else false
	)

	if not _looking_at.equals(new_looking_at):
		new_look_target.emit(new_looking_at)
		_looking_at = new_looking_at

	_handle_input(delta)
	move_and_slide()

	# Read after move_and_slide(): that's the call that updates is_on_floor()
	var new_is_on_floor: bool = is_on_floor()
	if _previous_is_on_floor != new_is_on_floor:
		is_on_floor_changed.emit(new_is_on_floor)
		_previous_is_on_floor = new_is_on_floor

	# respawn if out of bounds
	if position.y < -20:
		position = respawn_position
		reset_physics_interpolation()

func _handle_input(delta: float) -> void:
	var is_mouse_captured: bool = Input.mouse_mode == Input.MOUSE_MODE_CAPTURED
	# Updated every tick, even without the mouse, so a missed press/release edge can't leave it stuck
	_set_sprinting(is_mouse_captured and Input.is_action_pressed("sprint"))

	if not is_mouse_captured:
		if not _is_fly_mode:
			velocity.y -= gravity * delta
		return
	
	# Movement
	var input_direction: Vector2 = Input.get_vector("move_left", "move_right", "move_forward", "move_back")
	var camera_forward: Vector3 = -camera.global_basis.z
	camera_forward.y = 0.0
	camera_forward = camera_forward.normalized()
	var camera_right: Vector3 = camera.global_basis.x
	camera_right.y = 0.0
	camera_right = camera_right.normalized()
	var move_direction: Vector3 = camera_right * input_direction.x - camera_forward * input_direction.y

	var target_horizontal_velocity: Vector3 = move_direction * walk_speed * (sprint_speed_relative if _is_sprinting else 1.0)
	var target_vertical_velocity: float
	if _is_fly_mode:
		target_vertical_velocity = move_toward(velocity.y, Input.get_axis("fly_lower", "fly_higher") * flight_vertical_speed, ground_acceleration * delta)
	else:
		target_vertical_velocity = velocity.y - gravity * delta
	velocity = Vector3(
		move_toward(velocity.x, target_horizontal_velocity.x, (ground_acceleration if is_on_floor() or _is_fly_mode else air_acceleration) * delta),
		target_vertical_velocity,
		move_toward(velocity.z, target_horizontal_velocity.z, (ground_acceleration if is_on_floor() or _is_fly_mode else air_acceleration) * delta),
	)

	if Input.is_action_pressed("break_block"):
		_break_block()
	if Input.is_action_just_pressed("place_block"):
		_place_block()

	# Independent checks: two keys pressed on the same tick are both handled
	if Input.is_action_just_pressed("hotbar_1"):
		_select_block(ChunkData.STONE_ID)
	elif Input.is_action_just_pressed("hotbar_2"):
		_select_block(ChunkData.DIRT_ID)
	elif Input.is_action_just_pressed("hotbar_3"):
		_select_block(ChunkData.GRASS_ID)
	if Input.is_action_just_pressed("toggle_fly_mode"):
		_is_fly_mode = not _is_fly_mode

	if not _is_fly_mode and Input.is_action_just_pressed("jump"):
		if is_on_floor() or not $LateJumpTimer.is_stopped():
			if not is_on_floor():
				$LateJumpTimer.stop()
			velocity.y = _jump_velocity()
		else:
			$EarlyJumpTimer.start()	
	

func _on_world_world_built(world: World) -> void:
	self._world = world
	self.global_position = respawn_position

func _select_block(block_type: int) -> void:
	_selected_block = block_type
	new_selected_block.emit(block_type)

## Emits sprint_start / sprint_end only when the state actually changes.
func _set_sprinting(is_sprinting: bool) -> void:
	if is_sprinting == _is_sprinting:
		return
	_is_sprinting = is_sprinting
	if is_sprinting:
		sprint_start.emit()
	else:
		sprint_end.emit()

func _break_block() -> void:
	if _looking_at.no_hit:
		return
	if $BreakBlockTimer.is_stopped() or Input.is_action_just_pressed("break_block"):
		_world.set_block(_looking_at.position, ChunkData.AIR_ID)
		$BreakBlockTimer.start()

func _place_block() -> void:
	if _looking_at.no_hit:
		return

	var player_size: Vector3 = $CollisionShape3D.shape.size
	var player_aabb: AABB = AABB($CollisionShape3D.global_position - player_size / 2.0, player_size)
	var block_candidate_aabb: AABB = AABB(Vector3(_looking_at.get_neighbor_position()), Vector3.ONE)

	if player_aabb.intersects(block_candidate_aabb):
		return
		
	_world.set_block(_looking_at.get_neighbor_position(), _selected_block)


@warning_ignore("shadowed_variable_base_class")
func _on_is_on_floor_changed(is_on_floor: bool) -> void:
	if not is_on_floor and velocity.y <= 0:
		$LateJumpTimer.start()
	elif is_on_floor and not $EarlyJumpTimer.is_stopped():
			velocity.y = _jump_velocity()
			$EarlyJumpTimer.stop()
