class_name BlockInteractor extends Node
## What the player aims at, and breaking and placing blocks there.

const TOOL_HAND: ToolStats = preload("res://items/tools/tool_hand.tres")

signal target_changed(target: VoxelRaycast.Hit)
signal break_progress_changed(position: Vector3i, progress: float, block_type: BlockType)

@export var player: Player
@export var world: World
@export var reach: float = 5.0

## The break button is held and the player can act, whether or not it aims at a block.
var is_breaking: bool = false

var _target: VoxelRaycast.Hit = VoxelRaycast.Hit.build_no_hit()
var _breaker: BlockBreaker = BlockBreaker.new()
var _drop_rng: RandomNumberGenerator = RandomNumberGenerator.new()

func _ready() -> void:
	_breaker.progress_changed.connect(break_progress_changed.emit)

func _physics_process(delta: float) -> void:
	_update_target()
	var can_act: bool = player.can_act()
	is_breaking = can_act and Input.is_action_pressed("break_block")
	if is_breaking and not _target.no_hit:
		var block_type: BlockType = BlockRegistry.get_type(world.get_block(_target.position))
		if _breaker.update(delta, _target.position, block_type, _get_selected_tool()):
			_break_block(block_type)
	else:
		_breaker.reset()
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

func _break_block(block_type: BlockType) -> void:
	# Nodes never break (11.4 mines them in cycles instead).
	if BlockRegistry.is_node_part(block_type.id):
		return
	for stack: ItemStack in BreakRules.roll_drops(block_type, _get_selected_tool(), _drop_rng):
		var lost: int = player.inventory.add(stack.item, stack.count)
		if lost > 0:
			print("Inventory full: %d %s lost" % [lost, stack.item.display_name])
	world.set_block(_target.position, BlockRegistry.AIR_ID)
	_breaker.reset()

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
