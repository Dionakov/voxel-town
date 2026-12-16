class_name Main extends Node3D
## Wires the game together: loads or creates the world, puts the player in it, tells the world
## where the player is, respawns a player who fell out, sets the fog from the view distance,
## and saves (quicksave, autosave, on quit) through WorldSave.

var hillside_transform: ScreenshotTransform = preload("res://debug/screenshot_hillside.tres")
var horizon_transform: ScreenshotTransform = preload("res://debug/screenshot_horizon.tres")
var corner_transform: ScreenshotTransform = preload("res://debug/screenshot_corner.tres")

@export var world: World
@export var player: Player
@export var right_hand: RightHand
## Column (x, z) where the player starts and respawns. The height comes from the terrain.
@export var spawn_column: Vector2i = Vector2i.ZERO
@export var starting_items: Array[ItemDefinition]
## Respawn when the player's chunk is below this layer (they fell out of the world).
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
## State at the last save, to skip autosaves when nothing changed.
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
	player.inventory.selected_slot_changed.connect(func(_old: int, _new: int): $DebugUi.refresh_selected_item())
	player.inventory.selected_slot_changed.connect(func(_old: int, _new: int): player._block_breaker.reset())
	player.inventory.selected_slot_changed.connect(right_hand.on_inventory_selected_slot_changed)
	player.inventory.slot_changed.connect(func(_index: int): $DebugUi.refresh_selected_item())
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
		$DebugUi.refresh_selected_item()
		return

	world.setup(state.terrain_seed, state.edits)
	_spawn_position = world.get_spawn_position(spawn_column)
	_time_of_day.day = state.day
	_time_of_day.time_of_day = state.time_of_day
	player.respawn(state.player_position)
	player.is_fly_mode = state.is_fly_mode
	_first_person_camera.horizontal_angle = state.horizontal_angle
	_first_person_camera.vertical_angle = state.vertical_angle
	player.inventory.import_data(state.inventory)
	_saved_inventory_revision = player.inventory.get_revision()
	_saved_edit_revision = world.get_edit_revision()
	_saved_player_position = state.player_position
	print("Loaded world '%s', seed %d, %d edited chunks" % [world_name, state.terrain_seed, state.edits.size()])

func save_world() -> bool:
	if not _can_save:
		push_warning("Saving disabled: world '%s' couldn't be loaded" % world_name)
		return false
	var state: WorldSave.State = WorldSave.State.new()
	state.terrain_seed = world.terrain_seed
	state.day = _time_of_day.day
	state.time_of_day = _time_of_day.time_of_day
	state.player_position = player.position
	state.is_fly_mode = player.is_fly_mode
	state.horizontal_angle = _first_person_camera.horizontal_angle
	state.vertical_angle = _first_person_camera.vertical_angle
	state.edits = world.get_edits()
	state.inventory = player.inventory.export_data()
	if not _world_save.write(state):
		return false
	_saved_edit_revision = world.get_edit_revision()
	_saved_inventory_revision = player.inventory.get_revision()
	_saved_player_position = player.position
	return true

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
	$FirstPersonCamera.vertical_angle = screenshot_transform.rotation.x
	$FirstPersonCamera.horizontal_angle = screenshot_transform.rotation.y
	world.set_focus_chunk(WorldCoords.world_to_chunk(screenshot_transform.global_position))

func _input(event: InputEvent) -> void:
	if event.is_action_pressed("debug_teleport_hillside"):
		_teleport_hillside.call()
	if event.is_action_pressed("debug_teleport_horizon"):
		_teleport_horizon.call()
	if event.is_action_pressed("debug_teleport_corner"):
		_teleport_corner.call()
	if event.is_action_pressed("debug_quicksave"):
		save_world()
