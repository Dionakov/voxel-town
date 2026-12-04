class_name Main extends Node3D
## Wires the game together: puts the player in the world, tells the world where the player
## is, respawns a player who fell out, and sets the fog from the view distance.

var hillside_transform: ScreenshotTransform = preload("res://debug/screenshot_hillside.tres")
var horizon_transform: ScreenshotTransform = preload("res://debug/screenshot_horizon.tres")
var corner_transform: ScreenshotTransform = preload("res://debug/screenshot_corner.tres")

@export var world: World
@export var player: Player
## Column (x, z) where the player starts and respawns. The height comes from the terrain.
@export var spawn_column: Vector2i = Vector2i.ZERO
## Respawn when the player's chunk is below this layer (they fell out of the world).
@export var respawn_below_chunk_y: int = -20
@export var world_environment: WorldEnvironment

var _teleport_hillside: Callable = _teleport_player.bind(hillside_transform)
var _teleport_horizon: Callable = _teleport_player.bind(horizon_transform)
var _teleport_corner: Callable = _teleport_player.bind(corner_transform)

var _spawn_position: Vector3i

func _ready() -> void:
	# Children are ready before their parent: World and Player are set up by now.
	_update_fog()
	_spawn_position = world.get_spawn_position(spawn_column)
	player.respawn(_spawn_position)
	world.start(_spawn_position)
	$TimeOfDay.time_of_day = 0.22

func _on_player_chunk_position_changed(_old: Vector3i, new: Vector3i) -> void:
	if new.y < respawn_below_chunk_y:
		player.respawn(_spawn_position)
		# respawn() doesn't emit chunk_position_changed: give the world the new chunk ourselves.
		new = WorldCoords.world_to_chunk(player.position)
	world.set_focus_chunk(new)

## Chunks popping in at the horizon become mist: the fog ends a little before the view distance.
func _update_fog() -> void:
	if world_environment == null:
		return
	var environment: Environment = world_environment.environment
	environment.fog_depth_end = (world.load_radius + 1) * ChunkData.CHUNK_SIZE * 0.95
	environment.fog_depth_begin = environment.fog_depth_end * 0.8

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
