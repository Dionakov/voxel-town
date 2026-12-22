class_name Player extends CharacterBody3D

signal chunk_position_changed(old: Vector3i, new: Vector3i)
signal biome_changed(old: BiomeDefinition, new: BiomeDefinition)
signal is_on_floor_changed(is_on_floor: bool)
signal sprint_start
signal sprint_end

@export var jump_height: float = 1.25
@export var gravity: float = 30
@export var walk_speed: float = 4.3
@export var sprint_speed_relative: float = 1.3
@export var ground_acceleration: float = 30
@export var air_acceleration: float = 15
@export var is_fly_mode: bool = false
@export var flight_vertical_speed: float = 4.3
@export var swim_speed_relative: float = 0.6
@export var swim_rise_speed: float = 3.5
## Enough to get out over a bank 2 blocks above the feet.
@export var swim_climb_height: float = 2.1
@export var sink_speed: float = 2.0
@export var late_jump_seconds: float = 0.1
@export var early_jump_seconds: float = 0.1
@export var first_person_camera: FirstPersonCamera
@export var world: World

var camera: Camera3D
var is_frozen: bool = false
var inventory: Inventory

var _previous_is_on_floor: bool = false
var _is_sprinting: bool = false
var _chunk_position: Vector3i
var _biome: BiomeDefinition

func _ready() -> void:
	$LateJumpTimer.wait_time = late_jump_seconds
	$EarlyJumpTimer.wait_time = early_jump_seconds
	camera = first_person_camera.find_child("Camera3D")

func respawn(spawn_position: Vector3) -> void:
	position = spawn_position
	_chunk_position = WorldCoords.world_to_chunk(position)
	reset_physics_interpolation()

## For the save: plain data.
func export_data() -> Dictionary:
	return {"position": [position.x, position.y, position.z], "is_fly_mode": is_fly_mode}

func import_data(data: Dictionary) -> void:
	var saved_position: Variant = data.get("position")
	if saved_position is Array and saved_position.size() == 3:
		respawn(Vector3(saved_position[0], saved_position[1], saved_position[2]))
	else:
		push_warning("Player: unreadable saved position %s, not moved" % [saved_position])
	is_fly_mode = bool(data.get("is_fly_mode", false))

## Not frozen by loading, and the mouse isn't freed by a menu.
func can_act() -> bool:
	return Input.mouse_mode == Input.MOUSE_MODE_CAPTURED and not is_frozen

func overlaps_block(block_position: Vector3i) -> bool:
	var size: Vector3 = $CollisionShape3D.shape.size
	var body: AABB = AABB($CollisionShape3D.global_position - size / 2.0, size)
	return body.intersects(AABB(Vector3(block_position), Vector3.ONE))

func selected_item() -> ItemDefinition:
	var selected_stack: ItemStack = inventory.get_selected()
	return selected_stack.item if selected_stack else null

## Water reaches the hips.
func is_swimming() -> bool:
	return world.is_water(WorldCoords.world_to_block(position + Vector3.UP * 0.8))

func _get_swim_vertical_velocity(is_rising: bool, delta: float) -> float:
	if is_rising and is_on_wall():
		return _jump_velocity(swim_climb_height)
	return move_toward(velocity.y, swim_rise_speed if is_rising else -sink_speed, 2.0 * gravity * delta)

func _jump_velocity(height: float = jump_height) -> float:
	return sqrt(2 * gravity * height)

func _physics_process(delta: float) -> void:
	_handle_input(delta)
	move_and_slide()

	# Read after move_and_slide(): that's the call that updates is_on_floor()
	var new_is_on_floor: bool = is_on_floor()
	if _previous_is_on_floor != new_is_on_floor:
		is_on_floor_changed.emit(new_is_on_floor)
		_previous_is_on_floor = new_is_on_floor

	var new_chunk_position: Vector3i = WorldCoords.world_to_chunk(position)
	if new_chunk_position != _chunk_position:
		chunk_position_changed.emit(_chunk_position, new_chunk_position)
		_chunk_position = new_chunk_position

	var new_biome: BiomeDefinition = world.get_biome(WorldCoords.world_to_block(position))
	if new_biome != _biome:
		biome_changed.emit(_biome, new_biome)
		_biome = new_biome

func _handle_input(delta: float) -> void:
	var can_move: bool = can_act()
	# Updated every tick, even without the mouse, so a missed press/release edge can't leave it stuck
	_set_sprinting(can_move and Input.is_action_pressed("sprint"))

	var input_direction: Vector2 = Input.get_vector("move_left", "move_right", "move_forward", "move_back")
	var camera_forward: Vector3 = -camera.global_basis.z
	camera_forward.y = 0.0
	camera_forward = camera_forward.normalized()
	var camera_right: Vector3 = camera.global_basis.x
	camera_right.y = 0.0
	camera_right = camera_right.normalized()
	var move_direction: Vector3 = camera_right * input_direction.x - camera_forward * input_direction.y

	var target_horizontal_velocity: Vector3 = move_direction * walk_speed * (sprint_speed_relative if _is_sprinting else 1.0)
	if is_swimming() and not is_fly_mode:
		target_horizontal_velocity *= swim_speed_relative
	if not can_move:
		target_horizontal_velocity = Vector3.ZERO
	var target_vertical_velocity: float
	if is_fly_mode:
		target_vertical_velocity = move_toward(velocity.y, Input.get_axis("fly_lower", "fly_higher") * flight_vertical_speed, ground_acceleration * delta)
	elif is_swimming():
		target_vertical_velocity = _get_swim_vertical_velocity(can_move and Input.is_action_pressed("jump"), delta)
	else:
		target_vertical_velocity = velocity.y - gravity * delta
	target_vertical_velocity = 0.0 if is_frozen else target_vertical_velocity
	velocity = Vector3(
		move_toward(velocity.x, target_horizontal_velocity.x, (ground_acceleration if is_on_floor() or is_fly_mode else air_acceleration) * delta),
		target_vertical_velocity,
		move_toward(velocity.z, target_horizontal_velocity.z, (ground_acceleration if is_on_floor() or is_fly_mode else air_acceleration) * delta),
	)

	if not can_move:
		return

	# Independent checks: two keys pressed on the same tick are both handled
	for hotbar_i in Inventory.HOTBAR_SIZE:
		if Input.is_action_just_pressed("hotbar_%d" % (hotbar_i + 1)):
			inventory.selected_slot = hotbar_i

	if Input.is_action_just_pressed("hotbar_next"):
		inventory.next_selected()
	elif Input.is_action_just_pressed("hotbar_previous"):
		inventory.previous_selected()

	if Input.is_action_just_pressed("toggle_fly_mode"):
		is_fly_mode = not is_fly_mode

	if not is_fly_mode and Input.is_action_just_pressed("jump"):
		if is_on_floor() or not $LateJumpTimer.is_stopped():
			if not is_on_floor():
				$LateJumpTimer.stop()
			velocity.y = _jump_velocity()
		else:
			$EarlyJumpTimer.start()

## Emits sprint_start / sprint_end only when the state actually changes.
func _set_sprinting(is_sprinting: bool) -> void:
	if is_sprinting == _is_sprinting:
		return
	_is_sprinting = is_sprinting
	if is_sprinting:
		sprint_start.emit()
	else:
		sprint_end.emit()

@warning_ignore("shadowed_variable_base_class")
func _on_is_on_floor_changed(is_on_floor: bool) -> void:
	if not is_on_floor and velocity.y <= 0:
		$LateJumpTimer.start()
	elif is_on_floor and not $EarlyJumpTimer.is_stopped():
			velocity.y = _jump_velocity()
			$EarlyJumpTimer.stop()


func _on_world_loading() -> void:
	is_frozen = true


func _on_world_loaded(_loaded_world: World) -> void:
	is_frozen = false
