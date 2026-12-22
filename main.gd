class_name Main extends Node3D

var hillside_transform: ScreenshotTransform = preload("res://debug/screenshot_hillside.tres")
var horizon_transform: ScreenshotTransform = preload("res://debug/screenshot_horizon.tres")
var corner_transform: ScreenshotTransform = preload("res://debug/screenshot_corner.tres")

## Blocks from a node's anchor to where debug_teleport_node puts the player.
const NODE_VIEW_DISTANCE: int = 4

@export var world: World
@export var player: Player
@export var right_hand: RightHand
@export var spawn_column: Vector2i = Vector2i.ZERO
@export var starting_items: Array[ItemDefinition]
@export var respawn_below_chunk_y: int = -20
@export var world_environment: WorldEnvironment

@export_group("Save")
## Folder in user://worlds/.
@export var world_name: String = "default"
## Don't load the save: a new world, which the next save overwrites.
@export var start_fresh: bool = false
## Seed of a new world. 0 = random. (3293283 is the seed of the debug screenshot spots.)
@export var new_world_seed: int = 0
## Autosave period. Only saves if something changed.
@export var autosave_interval_seconds: float = 180.0

var _teleport_hillside: Callable = _teleport_player.bind(hillside_transform)
var _teleport_horizon: Callable = _teleport_player.bind(horizon_transform)
var _teleport_corner: Callable = _teleport_player.bind(corner_transform)

var _spawn_position: Vector3i
var _world_save: WorldSave
## False when a save exists but couldn't be read: never overwrite it with a new world.
var _can_save: bool = true
var _saved_edit_revision: int = -1
var _saved_inventory_revision: int = -1
var _saved_player_position: Vector3

@onready var _time_of_day: TimeOfDay = $TimeOfDay
@onready var _first_person_camera: FirstPersonCamera = $FirstPersonCamera

func _ready() -> void:
	# Children are ready before their parent: everything exists, nothing has started.
	_update_fog()
	_load_or_create_world()
	world.area_ready.connect(_on_first_area_ready, CONNECT_ONE_SHOT)
	# The camera's transform is only updated in its _process: build the direction from the angle.
	world.set_focus_direction(Vector3.FORWARD.rotated(Vector3.UP, _first_person_camera.horizontal_angle))
	world.start(WorldCoords.world_to_block(player.position))

	# Save on quit: we handle the close request ourselves.
	get_tree().auto_accept_quit = false
	var autosave_timer: Timer = Timer.new()
	autosave_timer.wait_time = autosave_interval_seconds
	autosave_timer.timeout.connect(_on_autosave_timeout)
	add_child(autosave_timer)
	autosave_timer.start()
	_bake_item_icons()

func _bake_item_icons() -> void:
	await IconBaker.bake_block_icons(self)
	$HUD/Hotbar.redraw()
	$HUD/BagScreen.redraw()

func _notification(what: int) -> void:
	if what == NOTIFICATION_WM_CLOSE_REQUEST:
		save_world()
		get_tree().quit()

## Order matters: the seed before the generator, the edits before the first chunk job, the
## player before the first scan (world.start(), in _ready()).
func _load_or_create_world() -> void:
	_world_save = WorldSave.new(world_name)
	var state: WorldSave.State = null
	if not start_fresh and _world_save.exists():
		state = _world_save.read()
		if state == null:
			_can_save = false
			push_error("Couldn't load world '%s': playing a new world, saving disabled so the save isn't overwritten" % world_name)

	player.inventory = Inventory.new()
	player.inventory.selected_slot_changed.connect(right_hand.on_inventory_selected_slot_changed)
	$HUD/Hotbar.bind(player.inventory)
	$HUD/BagScreen.bind(player.inventory)
	right_hand.on_inventory_selected_slot_changed(0, 0)
	if state == null:
		world.setup(new_world_seed if new_world_seed != 0 else randi(), {})
		_spawn_position = world.get_spawn_position(spawn_column)
		player.respawn(_spawn_position)
		print("New world '%s', seed %d" % [world_name, world.terrain_seed])
		for starting_item: ItemDefinition in starting_items:
			player.inventory.add(starting_item, starting_item.max_stack)
		return

	world.setup(state.terrain_seed, state.edits)
	_spawn_position = world.get_spawn_position(spawn_column)
	var saved_parts: Dictionary[String, Object] = _get_saved_parts()
	for section_name: String in saved_parts:
		if state.sections.has(section_name):
			saved_parts[section_name].import_data(state.sections[section_name])
	_mark_saved()
	print("Loaded world '%s', seed %d, %d edited chunks" % [world_name, state.terrain_seed, state.edits.size()])

## Each part saves its own section of the world file, with export_data() and import_data().
func _get_saved_parts() -> Dictionary[String, Object]:
	return {
		"player": player,
		"camera": _first_person_camera,
		"time": _time_of_day,
		"inventory": player.inventory,
	}

func save_world() -> bool:
	if not _can_save:
		push_warning("Saving disabled: world '%s' couldn't be loaded" % world_name)
		return false
	var state: WorldSave.State = WorldSave.State.new()
	state.terrain_seed = world.terrain_seed
	state.edits = world.get_edits()
	var saved_parts: Dictionary[String, Object] = _get_saved_parts()
	for section_name: String in saved_parts:
		state.sections[section_name] = saved_parts[section_name].export_data()
	if not _world_save.write(state):
		return false
	_mark_saved()
	return true

func _mark_saved() -> void:
	_saved_edit_revision = world.get_edit_revision()
	_saved_inventory_revision = player.inventory.get_revision()
	_saved_player_position = player.position

func _on_autosave_timeout() -> void:
	var has_moved: bool = player.position.distance_to(_saved_player_position) > 1.0
	var has_inventory_changed: bool = player.inventory.get_revision() != _saved_inventory_revision
	if world.get_edit_revision() != _saved_edit_revision or has_moved or has_inventory_changed:
		save_world()

## Standing inside a solid block means an edit didn't come back: say so, and lift the player.
func _on_first_area_ready(_world: World) -> void:
	var feet: Vector3i = WorldCoords.world_to_block(player.position)
	if not world.is_solid(feet) and not world.is_solid(feet + Vector3i.UP):
		return
	push_warning("Player loaded inside a solid block at %s: an edit didn't come back?" % feet)
	while world.is_solid(feet) or world.is_solid(feet + Vector3i.UP):
		feet += Vector3i.UP
	player.respawn(Vector3(player.position.x, feet.y, player.position.z))


func _process(_delta: float) -> void:
	var camera: Camera3D = get_viewport().get_camera_3d()
	if camera != null:
		world.set_focus_direction(-camera.global_basis.z)

func _on_player_chunk_position_changed(_old: Vector3i, new: Vector3i) -> void:
	if new.y < respawn_below_chunk_y:
		player.respawn(_spawn_position)
		# respawn() doesn't emit chunk_position_changed: give the world the new chunk ourselves.
		new = WorldCoords.world_to_chunk(player.position)
	world.set_focus_chunk(new)

## Chunks popping in at the horizon become mist: the fog ends a little before the view distance.
## The camera's far plane sits at the view distance too: aerial perspective samples the sky's
## radiance cubemap sharpest at Camera3D.far, so distant fogged chunks match the sky behind them.
func _update_fog() -> void:
	if world_environment == null:
		return
	var view_distance: float = (world.load_radius + 1) * ChunkData.CHUNK_SIZE
	var environment: Environment = world_environment.environment
	environment.fog_depth_end = view_distance * 0.95
	environment.fog_depth_begin = environment.fog_depth_end * 0.8
	if player != null and player.camera != null:
		player.camera.far = view_distance

func _teleport_player(screenshot_transform: ScreenshotTransform) -> void:
	player.respawn(screenshot_transform.global_position)
	_first_person_camera.vertical_angle = screenshot_transform.rotation.x
	_first_person_camera.horizontal_angle = screenshot_transform.rotation.y
	world.set_focus_chunk(WorldCoords.world_to_chunk(screenshot_transform.global_position))

## In front of the boulder, looking at it. That close, there's never a tree in between.
func _teleport_to_nearest_node() -> void:
	var anchor: Vector3i = world.find_nearest_node(WorldCoords.world_to_block(player.position))
	var feet: Vector3i = world.get_spawn_position(Vector2i(anchor.x + 1, anchor.z + NODE_VIEW_DISTANCE))
	player.respawn(feet)
	_first_person_camera.horizontal_angle = 0.0
	var eyes_to_boulder: Vector3 = Vector3(anchor + NodeFootprint.SIZE / 2) - (Vector3(feet) + $Player/PlayerEyes.position)
	_first_person_camera.vertical_angle = atan2(eyes_to_boulder.y, NODE_VIEW_DISTANCE)
	world.set_focus_chunk(WorldCoords.world_to_chunk(player.position))

func _input(event: InputEvent) -> void:
	if event.is_action_pressed("debug_teleport_hillside"):
		_teleport_hillside.call()
	if event.is_action_pressed("debug_teleport_horizon"):
		_teleport_horizon.call()
	if event.is_action_pressed("debug_teleport_corner"):
		_teleport_corner.call()
	if event.is_action_pressed("debug_teleport_node"):
		_teleport_to_nearest_node()
	if event.is_action_pressed("debug_quicksave"):
		save_world()
