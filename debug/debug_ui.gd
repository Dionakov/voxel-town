@tool
class_name DebugUi extends CanvasLayer

const text_template: String = \
	"FPS: {_fps}
	Worst frame (last 1 s): {_worst_frame_time}ms
	Faces: {_faces}
	Vertices: {_vertices}
	Mesh build time: {_mesh_build_time_us}us
	Collision build time: {_collision_build_time_us}us
	Selected block: {_selected_block_type}
	World pos: {_player_world_position}
	Block pos: {_player_block_position}
	Local pos: {_player_local_position}
	Chunk pos: {_player_chunk_position}
	Target: {_player_target}"

var _fps: int = -1
var _worst_frame_time: String = "?"
var _vertices: int = -1
var _faces: int = -1
var _mesh_build_time_us: int = -1
var _collision_build_time_us: int = -1
var _selected_block_type: String = "?"
var _player_world_position: String = ""
var _player_block_position: Vector3i = Vector3i()
var _player_local_position: Vector3i = Vector3i()
var _player_chunk_position: Vector3i = Vector3i()
var _player_target: String = "None"

@export var player: Player

var _world: World
## Longest frame seen in the current 1-second window, and how much of the window has passed.
var _worst_frame_seconds_in_window: float = 0.0
var _window_elapsed_seconds: float = 0.0

func _ready() -> void:
	_update_text()

func _process(delta: float) -> void:
	self._fps = round(Engine.get_frames_per_second())
	_track_worst_frame(delta)
	if visible:
		_update_text()

## Every second, publishes the longest frame of that second, then starts a new window.
## FPS is an average and hides a single slow frame; this number shows it.
func _track_worst_frame(delta: float) -> void:
	_worst_frame_seconds_in_window = maxf(_worst_frame_seconds_in_window, delta)
	_window_elapsed_seconds += delta
	if _window_elapsed_seconds >= 1.0:
		_worst_frame_time = "%.1f" % (_worst_frame_seconds_in_window * 1000.0)
		_worst_frame_seconds_in_window = 0.0
		_window_elapsed_seconds = 0.0

func _physics_process(_delta: float) -> void:
	if player:
		var world_pos: Vector3 = player.global_position
		_player_world_position = "(%.2f, %.2f, %.2f)" % [world_pos.x, world_pos.y, world_pos.z]
		_player_block_position = World.to_block_position(world_pos)
		_player_local_position = World.to_local_position(world_pos)
		_player_chunk_position = World.to_chunk_position(world_pos)

func _update_text() -> void:
	$Label.text = text_template.format(self)

func _input(event: InputEvent) -> void:
	if event.is_action_pressed("toggle_debug"):
		visible = not visible

func _on_chunk_collision_built(time_us: int) -> void:
	self._collision_build_time_us = time_us

func _on_chunk_mesh_built(time_us: int, vertices: int, faces: int) -> void:
	self._mesh_build_time_us = time_us
	self._vertices = vertices
	self._faces = faces


func _on_player_new_selected_block(block_type: int) -> void:
	_selected_block_type = BlockRegistry.get_type(block_type).name


func _on_player_new_look_target(target: VoxelRaycast.Hit) -> void:
	if not _world:
		return
	if target.no_hit:
		_player_target = "None"
		return
		
	_player_target = "%s at %s, normal %s, distance %.2f" % [BlockRegistry.get_type(_world.get_block(target.position)).name, target.position, target.normal, target.distance]


func _on_world_built(world: World) -> void:
	_world = world
