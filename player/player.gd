class_name Player extends CharacterBody3D

const TOOL_HAND: ToolStats = preload("res://items/tools/tool_hand.tres")

signal new_look_target(target: VoxelRaycast.Hit)
signal chunk_position_changed(old: Vector3i, new: Vector3i)
signal biome_changed(old: BiomeDefinition, new: BiomeDefinition)
signal is_on_floor_changed(is_on_floor: bool)
signal block_breaker_progress_changed(position: Vector3i, progress: float, block_type: BlockType)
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
@export var reach: float = 5.0
@export var late_jump_seconds: float = 0.1
@export var early_jump_seconds: float = 0.1
@export var first_person_camera: FirstPersonCamera

var camera: Camera3D
var is_frozen: bool = false
var inventory: Inventory

var _world: World
var _looking_at: VoxelRaycast.Hit = VoxelRaycast.Hit.build_no_hit()
var _previous_is_on_floor: bool = false
var _is_sprinting: bool = false
var _chunk_position: Vector3i
var _biome: BiomeDefinition
var _block_breaker: BlockBreaker = BlockBreaker.new()
var _drop_rng: RandomNumberGenerator = RandomNumberGenerator.new()

func _ready() -> void:
	$LateJumpTimer.wait_time = late_jump_seconds
	$EarlyJumpTimer.wait_time = early_jump_seconds
	camera = first_person_camera.find_child("Camera3D")
	_block_breaker.progress_changed.connect(block_breaker_progress_changed.emit)

func respawn(spawn_position: Vector3) -> void:
	position = spawn_position
	_chunk_position = WorldCoords.world_to_chunk(position)
	reset_physics_interpolation()

func _jump_velocity() -> float:
	return sqrt(2 * gravity * jump_height)

func _physics_process(delta: float) -> void:
	var new_looking_at: VoxelRaycast.Hit = VoxelRaycast.raycast(camera.global_position, -camera.global_basis.z, reach, func(hit_position: Vector3i) -> bool:
		return _world.is_targetable(hit_position) if _world else false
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

	var new_chunk_position: Vector3i = WorldCoords.world_to_chunk(position)
	if new_chunk_position != _chunk_position:
		chunk_position_changed.emit(_chunk_position, new_chunk_position)
		_chunk_position = new_chunk_position

	if _world:
		var new_biome: BiomeDefinition = _world.get_biome(WorldCoords.world_to_block(position))
		if new_biome != _biome:
			biome_changed.emit(_biome, new_biome)
			_biome = new_biome
			
		

func _handle_input(delta: float) -> void:
	var is_mouse_captured: bool = Input.mouse_mode == Input.MOUSE_MODE_CAPTURED
	var can_move: bool = is_mouse_captured and not is_frozen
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
	if not can_move:
		target_horizontal_velocity = Vector3.ZERO
	var target_vertical_velocity: float
	if is_fly_mode:
		target_vertical_velocity = move_toward(velocity.y, Input.get_axis("fly_lower", "fly_higher") * flight_vertical_speed, ground_acceleration * delta)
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

	if Input.is_action_pressed("break_block"):
		if _block_breaker.update(delta, _looking_at.position, _world.get_block(_looking_at.position), selected_tool()):
			_break_block()
	else:
		_block_breaker.reset()
	if Input.is_action_just_pressed("place_block"):
		_place_block()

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
	
func selected_item() -> ItemDefinition:
	var selected_slot: ItemStack = inventory.get_selected()
	if not selected_slot:
		return null
	return selected_slot.item

func selected_tool() -> ToolStats:
	var selected_slot: ItemStack = inventory.get_selected()
	if not selected_slot or not selected_slot.item.tool:
		return TOOL_HAND
	return selected_slot.item.tool
	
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
	var block: BlockType = BlockRegistry.get_type(_world.get_block(_looking_at.position))
	# Nodes never break (11.4 mines them in cycles instead).
	if BlockRegistry.is_node_part(block.id):
		return
	for stack: ItemStack in BreakRules.roll_drops(block, selected_tool(), _drop_rng):
		var lost: int = inventory.add(stack.item, stack.count)
		if lost > 0:
			print("Inventory full: %d %s lost" % [lost, stack.item.display_name])
	_world.set_block(_looking_at.position, BlockRegistry.AIR_ID)

func _place_block() -> void:
	if _looking_at.no_hit:
		return

	@warning_ignore("shadowed_variable")
	var selected_item: ItemStack = inventory.get_selected()
	if not selected_item or not selected_item.placeable_block():
		return

	var target: Vector3i = _looking_at.get_neighbor_position()
	if BlockRegistry.get_type(_world.get_block(_looking_at.position)).is_replaceable:
		target = _looking_at.position

	var player_size: Vector3 = $CollisionShape3D.shape.size
	var player_aabb: AABB = AABB($CollisionShape3D.global_position - player_size / 2.0, player_size)
	var block_candidate_aabb: AABB = AABB(Vector3(target), Vector3.ONE)

	if player_aabb.intersects(block_candidate_aabb):
		return

	if _world.set_block(target, selected_item.placeable_block().id):
		inventory.remove_from_slot(inventory.selected_slot, 1)


@warning_ignore("shadowed_variable_base_class")
func _on_is_on_floor_changed(is_on_floor: bool) -> void:
	if not is_on_floor and velocity.y <= 0:
		$LateJumpTimer.start()
	elif is_on_floor and not $EarlyJumpTimer.is_stopped():
			velocity.y = _jump_velocity()
			$EarlyJumpTimer.stop()


func _on_world_loading() -> void:
	is_frozen = true


func _on_world_loaded(world: World) -> void:
	self._world = world
	is_frozen = false
