class_name DebugUi extends CanvasLayer

const text_template: String = \
	"Day {_day}, {_time} (Sun {_sun_elevation}°)
	FPS: {_fps}
	Worst frame (last 1 s): {_worst_frame_time}ms
	Chunk jobs: {_chunk_jobs}
	Job stats (avg duration, measured rate):
{_average_job_duration}
	Selected item: {_selected_item}
	World pos: {_player_world_position}
	Chunk pos: {_player_chunk_position}
	Local pos: {_player_local_position}
	Biome: {_player_biome}
	Target: {_player_target}"

var _day: int = 1
var _time: String = ""
var _sun_elevation: int = 0
var _fps: int = -1
var _worst_frame_time: String = "?"
var _chunk_jobs: String = "?"
var _average_job_duration: String = ""
var _selected_item: String = "Empty"
var _player_world_position: String = ""
var _player_chunk_position: Vector3i = Vector3i()
var _player_local_position: Vector3i = Vector3i()
var _player_biome: String = "Unknown"
var _player_target: String = "None"

@export var player: Player
@export var time_of_day: TimeOfDay
@export var sun_and_moon: SunAndMoon

var _world: World
## Longest frame seen in the current 1-second window, and how much of the window has passed.
var _worst_frame_seconds_in_window: float = 0.0
var _window_elapsed_seconds: float = 0.0

func _ready() -> void:
	_update_text()

func _process(delta: float) -> void:
	self._fps = round(Engine.get_frames_per_second())
	if time_of_day:
		_time = time_of_day.get_formatted_time()
	if sun_and_moon:
		_sun_elevation = roundi(rad_to_deg(asin(sun_and_moon.get_sun_elevation())))
	if _world:
		var queue_stats: Dictionary = _world.get_queue_stats()
		_chunk_jobs = "%d pending, %d running, %d to apply" % [queue_stats.pending, queue_stats.running, queue_stats.waiting_to_apply]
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
		_player_local_position = WorldCoords.world_to_local(world_pos)
		_player_chunk_position = WorldCoords.world_to_chunk(world_pos)

func _update_text() -> void:
	$Label.text = text_template.format(self)

func _input(event: InputEvent) -> void:
	if event.is_action_pressed("toggle_debug"):
		visible = not visible
	elif event.is_action_pressed("debug_print_chunks") and _world:
		_print_chunk_counts()

## Walks every chunk entry, so only on demand (C key).
func _print_chunk_counts() -> void:
	var counts: Dictionary = _world.count_chunks()
	print("Chunk entries: %d (with data: %d, with a node: %d), per state: %s" % [counts.entries, counts.with_data, counts.with_node, counts.states])
	print("Jobs: ", _world.get_queue_stats()) 

func refresh_selected_item() -> void:
	var selected_stack: ItemStack = player.inventory.get_selected()
	if not selected_stack:
		_selected_item = "Empty"
	else:
		_selected_item = "%s x%s" % [selected_stack.item.display_name, selected_stack.count]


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
	_world.job_stats.connect(_on_world_job_stats)

func _on_world_job_stats(average_duration_us_per_type: Dictionary[ChunkJob.Type, float], completed_per_second_per_type: Dictionary[ChunkJob.Type, float]) -> void:
	_average_job_duration = ""
	for type_name: String in ChunkJob.Type.keys():
		var type: ChunkJob.Type = ChunkJob.Type.get(type_name)
		if average_duration_us_per_type.has(type):
			_average_job_duration += "	  %s: %.2fms, %.f/s\n" % [type_name, average_duration_us_per_type[type] / 1000.0, completed_per_second_per_type[type]]

func _on_player_biome_changed(_old: BiomeDefinition, new: BiomeDefinition) -> void:
	_player_biome = new.name


func _on_day_changed(_old: int, new: int) -> void:
	_day = new
