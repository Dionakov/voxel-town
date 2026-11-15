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
@export var ground_acceleration: float = 0.5
@export var air_acceleration: float = 0.2
@export var flight_vertical_speed: float = 4.3
@export var reach: float = 5.0
@export var late_jump_seconds: float = 0.1
@export var early_jump_seconds: float = 0.1

@export var respawn_position: Vector3 = Vector3(0, 18, 0)

var _world: World
var _looking_at: VoxelRaycast.Hit = VoxelRaycast.Hit.build_no_hit()
var _selected_block: int
var _previous_is_on_floor: bool = false
var _is_fly_mode: bool = false

func _ready() -> void:
	$LateJumpTimer.wait_time = late_jump_seconds
	$EarlyJumpTimer.wait_time = early_jump_seconds
	_select_block(ChunkData.STONE_ID)

func _jump_velocity() -> float:
	return sqrt(2 * gravity * jump_height)

func _process(delta: float) -> void:
	if Input.is_action_pressed("break_block"):
		_break_block()

func _physics_process(delta: float) -> void:
	var camera: Camera3D = get_viewport().get_camera_3d()
	# Look direction raycast
	var new_looking_at = VoxelRaycast.raycast(camera.global_position, -camera.global_basis.z, reach, func(hit_position: Vector3):
		return _world.is_solid(hit_position) if _world else false
	)

	if not _looking_at.equals(new_looking_at):
		new_look_target.emit(new_looking_at)
		_looking_at = new_looking_at
	
	# Movement
	var input_direction: Vector2 = Input.get_vector("move_left", "move_right", "move_forward", "move_back")
	var camera_forward: Vector3 = -camera.global_basis.z
	camera_forward.y = 0.0
	camera_forward = camera_forward.normalized()
	var camera_right: Vector3 = camera.global_basis.x
	camera_right.y = 0.0
	camera_right = camera_right.normalized()
	var move_direction: Vector3 = camera_right * input_direction.x - camera_forward * input_direction.y

	var is_sprinting = Input.is_action_pressed("sprint")
	var target_horizontal_velocity = move_direction * walk_speed * (sprint_speed_relative if is_sprinting else 1)
	var horizontal_velocity = velocity.move_toward(target_horizontal_velocity, ground_acceleration if is_on_floor() or _is_fly_mode else air_acceleration)
	var flight_vertical_velocity = move_toward(velocity.y, Input.get_axis("fly_lower", "fly_higher") * flight_vertical_speed, ground_acceleration)
	velocity = Vector3(horizontal_velocity.x, velocity.y - gravity * delta if not _is_fly_mode else flight_vertical_velocity, horizontal_velocity.z)

	var new_is_on_floor = is_on_floor()
	if Input.is_action_just_pressed("jump"):
		if new_is_on_floor or not $LateJumpTimer.is_stopped():
			if not new_is_on_floor:
				$LateJumpTimer.stop()
			velocity.y = _jump_velocity()
		else:
			$EarlyJumpTimer.start()	
		
	move_and_slide()

	if _previous_is_on_floor != new_is_on_floor:
		is_on_floor_changed.emit(new_is_on_floor)
		_previous_is_on_floor = new_is_on_floor

	# respawn if out of bounds
	if position.y < -20:
		position = respawn_position
		reset_physics_interpolation()


func _on_world_world_built(world: World) -> void:
	self._world = world

func _input(event) -> void:
	if event.is_action_pressed("place_block"):
		_place_block()
	elif event.is_action_pressed("hotbar_1"):
		_select_block(ChunkData.STONE_ID)
	elif event.is_action_pressed("hotbar_2"):
		_select_block(ChunkData.DIRT_ID)
	elif event.is_action_pressed("hotbar_3"):
		_select_block(ChunkData.GRASS_ID)
	elif event.is_action_pressed("toggle_fly_mode"):
		_is_fly_mode = not _is_fly_mode
	elif event.is_action_pressed("sprint"):
		sprint_start.emit()
	elif event.is_action_released("sprint"):
		sprint_end.emit()

func _select_block(block_type: int):
	_selected_block = block_type
	new_selected_block.emit(block_type)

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
	var player_aabb = AABB(global_position - player_size / 2.0, player_size)
	var block_candidate_aabb = AABB(_looking_at.get_neighbor_position(), Vector3(1, 1, 1))

	if player_aabb.intersects(block_candidate_aabb):
		return
		
	_world.set_block(_looking_at.get_neighbor_position(), _selected_block)


func _on_late_jump_timer_timeout() -> void:
	$LateJumpTimer.stop()

func _on_is_on_floor_changed(is_on_floor: bool) -> void:
	if not is_on_floor and velocity.y <= 0:
		$LateJumpTimer.start()
	elif is_on_floor and not $EarlyJumpTimer.is_stopped():
			velocity.y = _jump_velocity()
			$EarlyJumpTimer.stop()

func _on_early_jump_timer_timeout() -> void:
	$EarlyJumpTimer.stop()

func _on_break_block_timer_timeout() -> void:
	$BreakBlockTimer.stop()
