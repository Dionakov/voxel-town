extends SceneTree
## Plays a scene from a plan: timed inputs, screenshots, frame times. Started by playtest.sh,
## which also explains the plan format.

const REPORT_PREFIX: String = "PLAYTEST"
const LOADING_TIMEOUT_USEC: int = 30_000_000
const PRESS_MS: float = 50.0
const SAMPLE_PERIOD_MS: float = 1000.0
## Leaves time for the last messages to reach the profiler listener.
const QUIT_DELAY_SECONDS: float = 0.3
const SLOW_FRAME_MS: float = 1000.0 / 60.0

## One moment of the plan: what to do, and when.
class TimedStep:
	var at_ms: float
	var run: Callable

	func _init(step_at_ms: float, step: Callable) -> void:
		at_ms = step_at_ms
		run = step

var _plan: Dictionary
var _output_dir: String
var _steps: Array[TimedStep] = []
var _scene: Node
var _frame_times_ms: PackedFloat64Array = []
var _launch_usec: int
var _start_usec: int = -1
var _previous_frame_usec: int
var _is_done: bool = false


func _initialize() -> void:
	var arguments: PackedStringArray = OS.get_cmdline_user_args()
	var parsed_plan: Variant = JSON.parse_string(FileAccess.get_file_as_string(arguments[0]))
	if not parsed_plan is Dictionary:
		_fail("can't read the plan %s" % arguments[0])
		return
	_plan = parsed_plan
	_output_dir = arguments[1]

	var scene_path: String = _plan.get("scene", "res://main.tscn")
	var packed_scene: PackedScene = load(scene_path)
	if packed_scene == null:
		_fail("can't load the scene %s" % scene_path)
		return
	if not _plan.get("vsync", true):
		DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	if not _read_steps():
		return
	_scene = packed_scene.instantiate()
	# Before the scene enters the tree: _ready() reads its exports.
	var properties: Dictionary = _plan.get("properties", {})
	for property_name: String in properties:
		_scene.set(property_name, properties[property_name])
	_launch_usec = Time.get_ticks_usec()
	root.add_child(_scene)
	current_scene = _scene


func _process(_delta: float) -> bool:
	if _is_done:
		return false
	var now_usec: int = Time.get_ticks_usec()
	if _start_usec < 0:
		if _is_loading() and now_usec - _launch_usec < LOADING_TIMEOUT_USEC:
			return false
		_start_usec = now_usec
		_previous_frame_usec = now_usec
		_tell_listener("start")
		return false

	_frame_times_ms.append((now_usec - _previous_frame_usec) / 1000.0)
	_previous_frame_usec = now_usec
	var elapsed_ms: float = (now_usec - _start_usec) / 1000.0
	while not _steps.is_empty() and _steps[0].at_ms <= elapsed_ms:
		var step: TimedStep = _steps.pop_front()
		step.run.call()
	if elapsed_ms >= float(_plan.get("duration_ms", 5000)):
		_is_done = true
		_finish()
	return false


## The plan's clock starts when the first area of the world is ready, if the scene has a world.
func _is_loading() -> bool:
	var world: World = _scene.get("world") as World
	return world != null and world.is_loading


func _read_steps() -> bool:
	for input: Dictionary in _plan.get("inputs", []):
		var at_ms: float = input.at_ms
		var release_ms: float = at_ms + float(input.get("hold_ms", PRESS_MS))
		if input.has("action"):
			if not InputMap.has_action(input.action):
				_fail("unknown input action '%s'" % input.action)
				return false
			_steps.append(TimedStep.new(at_ms, _send_action.bind(input.action, true)))
			_steps.append(TimedStep.new(release_ms, _send_action.bind(input.action, false)))
		elif input.has("look"):
			_steps.append(TimedStep.new(at_ms, _send_look.bind(Vector2(input.look[0], input.look[1]))))
		elif input.has("click"):
			var click_position: Vector2 = Vector2(input.click[0], input.click[1])
			_steps.append(TimedStep.new(at_ms, _send_click.bind(click_position, true)))
			_steps.append(TimedStep.new(release_ms, _send_click.bind(click_position, false)))
		else:
			_fail("an input needs 'action', 'look' or 'click': %s" % input)
			return false
	for screenshot: Dictionary in _plan.get("screenshots", []):
		_steps.append(TimedStep.new(screenshot.at_ms, _save_screenshot.bind(screenshot.name)))
	var sample_ms: float = 0.0
	while sample_ms < float(_plan.get("duration_ms", 5000)):
		_steps.append(TimedStep.new(sample_ms, _print_counters.bind(sample_ms)))
		sample_ms += SAMPLE_PERIOD_MS
	_steps.sort_custom(func(a: TimedStep, b: TimedStep) -> bool: return a.at_ms < b.at_ms)
	return true


func _send_action(action: String, is_pressed: bool) -> void:
	var event: InputEventAction = InputEventAction.new()
	event.action = action
	event.pressed = is_pressed
	Input.parse_input_event(event)


func _send_look(motion: Vector2) -> void:
	var event: InputEventMouseMotion = InputEventMouseMotion.new()
	event.relative = motion
	event.screen_relative = motion
	Input.parse_input_event(event)


func _send_click(click_position: Vector2, is_pressed: bool) -> void:
	var event: InputEventMouseButton = InputEventMouseButton.new()
	event.button_index = MOUSE_BUTTON_LEFT
	event.position = click_position
	event.global_position = click_position
	event.pressed = is_pressed
	Input.parse_input_event(event)


func _save_screenshot(screenshot_name: String) -> void:
	await RenderingServer.frame_post_draw
	var path: String = _output_dir.path_join(screenshot_name + ".png")
	var error: Error = root.get_texture().get_image().save_png(path)
	if error != OK:
		push_error("Can't save %s: %s" % [path, error_string(error)])
		return
	print("%s screenshot %s" % [REPORT_PREFIX, path])


func _print_counters(at_ms: float) -> void:
	print("%s at %.0f s: %d draw calls, %d triangles, %d nodes, %.0f MB memory, %.0f MB video memory" % [
		REPORT_PREFIX,
		at_ms / 1000.0,
		Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME),
		Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME),
		Performance.get_monitor(Performance.OBJECT_NODE_COUNT),
		Performance.get_monitor(Performance.MEMORY_STATIC) / 1048576.0,
		Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED) / 1048576.0,
	])


func _finish() -> void:
	_tell_listener("stop")
	_print_frame_times()
	await create_timer(QUIT_DELAY_SECONDS).timeout
	# Not quit(): Godot often aborts on quit while chunk jobs are pending ("recursive_mutex lock
	# failed"), which opens a macOS crash window after every run.
	OS.kill(OS.get_process_id())


func _print_frame_times() -> void:
	var sorted_times: PackedFloat64Array = _frame_times_ms.duplicate()
	sorted_times.sort()
	var frame_count: int = sorted_times.size()
	var total_ms: float = 0.0
	var slow_count: int = 0
	for frame_time_ms: float in sorted_times:
		total_ms += frame_time_ms
		if frame_time_ms > SLOW_FRAME_MS:
			slow_count += 1
	print("%s frames: %d, average %.2f ms (%.0f FPS), median %.2f, 99%% under %.2f, worst %.2f, slower than 60 FPS: %d" % [
		REPORT_PREFIX,
		frame_count,
		total_ms / frame_count,
		1000.0 * frame_count / total_ms,
		sorted_times[floori(frame_count * 0.5)],
		sorted_times[floori(frame_count * 0.99)],
		sorted_times[frame_count - 1],
		slow_count,
	])


func _tell_listener(message: String) -> void:
	if EngineDebugger.is_active():
		EngineDebugger.send_message("playtest:" + message, [])


func _fail(reason: String) -> void:
	_is_done = true
	printerr("%s failed: %s" % [REPORT_PREFIX, reason])
	quit(1)
