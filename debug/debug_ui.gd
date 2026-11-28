class_name DebugUi extends CanvasLayer

const text_template: String = \
	"FPS: {_fps}
	Worst frame (last 1 s): {_worst_frame_time}ms
	Chunk jobs: {_chunk_jobs}
	Avg job duration: {_average_job_duration}
	Selected block: {_selected_block_type}
	World pos: {_player_world_position}
	Chunk pos: {_player_chunk_position}
	Local pos: {_player_local_position}
	Biome: {_player_biome}
	Target: {_player_target}"

var _fps: int = -1
var _worst_frame_time: String = "?"
var _chunk_jobs: int = 0
var _average_job_duration: String = "0ms"
var _selected_block_type: String = "?"
var _player_world_position: String = ""
var _player_chunk_position: Vector3i = Vector3i()
var _player_local_position: Vector3i = Vector3i()
var _player_biome: String = "Unknown"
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
	if _world:
		self._chunk_jobs = _world.get_chunk_jobs_count()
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
		_player_local_position = World.to_local_position(world_pos)
		_player_chunk_position = World.to_chunk_position(world_pos)

func _update_text() -> void:
	$Label.text = text_template.format(self)

func _input(event: InputEvent) -> void:
	if event.is_action_pressed("toggle_debug"):
		visible = not visible

func _on_player_new_selected_block(block_type: int) -> void:
	_selected_block_type = BlockRegistry.get_type(block_type).name


func _on_player_new_look_target(target: VoxelRaycast.Hit) -> void:
	if not _world:
		return
	if target.no_hit:
		_player_target = "None"
		return
		
	_player_target = "%s at %s, normal %s, distance %.2f" % [BlockRegistry.get_type(_world.get_block(target.position)).name, target.position, target.normal, target.distance]


func _on_world_loaded(world: World) -> void:
	if _world == world:
		return
	
	_world = world
	_world.chunk_queue.average_job_duration.connect(_on_chunk_queue_average_job_duration)

func _on_chunk_queue_average_job_duration(average_duration_per_type: Dictionary[ChunkJob.Type, float]) -> void:
	_average_job_duration = ""
	for type_name: String in ChunkJob.Type.keys():
		var type: ChunkJob.Type = ChunkJob.Type.get(type_name)
		if average_duration_per_type.has(type):
			_average_job_duration += "%s: %.2fms (%.f/s)\n" % [type_name, average_duration_per_type[type] / 1000.0, 1000000.0 / average_duration_per_type[type]]

func _on_player_biome_changed(_old: BiomeDefinition, new: BiomeDefinition) -> void:
	_player_biome = new.name
