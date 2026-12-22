class_name BlockInteractor extends Node
## What the player aims at, and breaking and placing blocks there.

const TOOL_HAND: ToolStats = preload("res://items/tools/tool_hand.tres")

signal target_changed(target: VoxelRaycast.Hit)
signal break_progress_changed(position: Vector3i, progress: float, block_type: BlockType)
signal node_gave_ore(block_type: BlockType)

@export var player: Player
@export var world: World
@export var reach: float = 5.0

## The break button is held and the player can act, whether or not it aims at a block.
var is_breaking: bool = false

var _target: VoxelRaycast.Hit = VoxelRaycast.Hit.build_no_hit()
var _breaker: BlockBreaker = BlockBreaker.new()
var _shaken_boulder: Boulder
var _drop_rng: RandomNumberGenerator = RandomNumberGenerator.new()

func _ready() -> void:
	_breaker.progress_changed.connect(break_progress_changed.emit)

func _physics_process(delta: float) -> void:
	_update_target()
	var can_act: bool = player.can_act()
	is_breaking = can_act and Input.is_action_pressed("break_block")
	if is_breaking and not _target.no_hit:
		var node_anchor: Variant = world.find_node_anchor(_target.position)
		if node_anchor != null:
			_mine_node(delta, node_anchor)
		else:
			_break_block(delta)
	else:
		_stop_breaking()
	if can_act and Input.is_action_just_pressed("place_block"):
		_place_block()

func _update_target() -> void:
	var camera: Camera3D = player.camera
	var target: VoxelRaycast.Hit = VoxelRaycast.raycast(camera.global_position, -camera.global_basis.z, reach, world.is_targetable)
	if not _target.equals(target):
		_target = target
		target_changed.emit(target)

func _get_selected_tool() -> ToolStats:
	var item: ItemDefinition = player.selected_item()
	if not item or not item.tool:
		return TOOL_HAND
	return item.tool

func _break_block(delta: float) -> void:
	_stop_shaking_boulder()
	var block_type: BlockType = BlockRegistry.get_type(world.get_block(_target.position))
	if not _breaker.update(delta, _target.position, block_type, _get_selected_tool()):
		return
	_collect_drops(block_type)
	world.set_block(_target.position, world.get_block_left_by_digging(_target.position))
	_breaker.reset()

## Breaks the anchor rather than the aimed block: sweeping across the boulder must not restart the cycle.
func _mine_node(delta: float, anchor: Vector3i) -> void:
	var block_type: BlockType = BlockRegistry.get_type(world.get_block(anchor))
	var boulder: Boulder = world.find_boulder(anchor)
	var is_cycle_done: bool = _breaker.update(delta, anchor, block_type, _get_selected_tool())
	_shake_boulder(boulder, _breaker.get_progress_ratio())
	if not is_cycle_done:
		return
	_breaker.start_next_cycle()
	var gave_ore: bool = _collect_drops(block_type)
	if gave_ore:
		node_gave_ore.emit(block_type)
		if boulder:
			boulder.pop()

func _stop_breaking() -> void:
	_breaker.reset()
	_stop_shaking_boulder()

func _shake_boulder(boulder: Boulder, progress_ratio: float) -> void:
	if boulder != _shaken_boulder:
		_stop_shaking_boulder()
	_shaken_boulder = boulder
	if boulder:
		boulder.shake(progress_ratio)

func _stop_shaking_boulder() -> void:
	if is_instance_valid(_shaken_boulder):
		_shaken_boulder.stop_shaking()
	_shaken_boulder = null

func _collect_drops(block_type: BlockType) -> bool:
	var stacks: Array[ItemStack] = BreakRules.roll_drops(block_type, _get_selected_tool(), _drop_rng)
	for stack: ItemStack in stacks:
		var lost: int = player.inventory.add(stack.item, stack.count)
		if lost > 0:
			print("Inventory full: %d %s lost" % [lost, stack.item.display_name])
	return not stacks.is_empty()

func _place_block() -> void:
	if _target.no_hit:
		return
	var item: ItemDefinition = player.selected_item()
	if not item or not item.block:
		return

	var target: Vector3i = _target.get_neighbor_position()
	if BlockRegistry.get_type(world.get_block(_target.position)).is_replaceable:
		target = _target.position
	if player.overlaps_block(target):
		return
	if world.set_block(target, item.block.id):
		player.inventory.remove_from_slot(player.inventory.selected_slot, 1)
