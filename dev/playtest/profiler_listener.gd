extends SceneTree
## Stands in for the editor's debugger: the game connects here (--remote-debug), and this asks
## it for the data of the editor's Profiler tab. Started by playtest.sh --profile.
## The message format is Godot's internal one (checked with 4.7) and can change between versions.

const MAX_FUNCTIONS: int = 512
const SHOWN_FUNCTIONS: int = 25
const MAIN_THREAD_ID: int = 1
const CONNECTION_TIMEOUT_MSEC: int = 20_000
const PACKET_BUFFER_BYTES: int = 8 << 20
## Layout of a "servers:profile_frame" message.
const FRAME_TIME_INDEX: int = 1
const PROCESS_TIME_INDEX: int = 2
const PHYSICS_TIME_INDEX: int = 3
const SERVER_COUNT_INDEX: int = 6
const VALUES_PER_FUNCTION: int = 5

class FunctionCost:
	var calls: int = 0
	var own_seconds: float = 0.0
	var total_seconds: float = 0.0

var _server: TCPServer = TCPServer.new()
var _connection: StreamPeerTCP
var _packets: PacketPeerStream = PacketPeerStream.new()
var _function_names: Dictionary[int, String] = {}
var _function_costs: Dictionary[int, FunctionCost] = {}
var _frame_count: int = 0
var _frame_seconds: float = 0.0
var _process_seconds: float = 0.0
var _physics_seconds: float = 0.0


func _initialize() -> void:
	_packets.input_buffer_max_size = PACKET_BUFFER_BYTES
	var error: Error = _server.listen(0, "127.0.0.1")
	if error != OK:
		printerr("Can't listen for the game: %s" % error_string(error))
		quit(1)
		return
	# playtest.sh waits for this line.
	print("LISTENING %d" % _server.get_local_port())


func _process(_delta: float) -> bool:
	if _connection == null:
		if _server.is_connection_available():
			_connection = _server.take_connection()
			_packets.stream_peer = _connection
		elif Time.get_ticks_msec() > CONNECTION_TIMEOUT_MSEC:
			printerr("The game didn't connect")
			quit(1)
		return false
	_connection.poll()
	while _packets.get_available_packet_count() > 0:
		var message: Variant = _packets.get_var()
		if message is Array and message.size() == 3:
			_handle_message(message[0], message[1], message[2])
	if _connection.get_status() != StreamPeerTCP.STATUS_CONNECTED:
		_print_report()
		return true
	return false


func _handle_message(message_name: String, thread_id: int, data: Array) -> void:
	match message_name:
		"playtest:start":
			_send("profiler:servers", MAIN_THREAD_ID, [true, [MAX_FUNCTIONS, false]])
		"playtest:stop":
			_send("profiler:servers", MAIN_THREAD_ID, [false, []])
		"servers:function_signature":
			_function_names[data[1]] = data[0]
		"servers:profile_frame":
			_add_frame(data)
		"debug_enter":
			# A script error pauses the game, as it does in the editor: let it go on.
			_send("continue", thread_id, [])


func _send(message_name: String, thread_id: int, data: Array) -> void:
	_packets.put_var([message_name, thread_id, data])


func _add_frame(data: Array) -> void:
	_frame_count += 1
	_frame_seconds += data[FRAME_TIME_INDEX]
	_process_seconds += data[PROCESS_TIME_INDEX]
	_physics_seconds += data[PHYSICS_TIME_INDEX]
	# Skip the engine servers: a name, a value count, then the values.
	var index: int = SERVER_COUNT_INDEX + 1
	for server_index: int in data[SERVER_COUNT_INDEX]:
		index += 2 + data[index + 1]
	var function_end: int = index + 1 + data[index]
	index += 1
	while index < function_end:
		var cost: FunctionCost = _function_costs.get_or_add(data[index], FunctionCost.new())
		cost.calls += data[index + 1]
		cost.own_seconds += data[index + 2]
		cost.total_seconds += data[index + 3]
		index += VALUES_PER_FUNCTION


func _print_report() -> void:
	if _frame_count == 0:
		print("PROFILE: no data received")
		return
	print("PROFILE %d frames, average: frame %.2f ms, process %.2f ms, physics %.2f ms" % [
		_frame_count, _to_ms_per_frame(_frame_seconds), _to_ms_per_frame(_process_seconds), _to_ms_per_frame(_physics_seconds)])
	print("Script functions by total time. Worker threads are included, so a time can exceed the frame's.")
	print("%10s %10s %10s  %s" % ["total ms/f", "own ms/f", "calls", "function"])
	var function_ids: Array[int] = _function_costs.keys()
	function_ids.sort_custom(func(a: int, b: int) -> bool:
		return _function_costs[a].total_seconds > _function_costs[b].total_seconds)
	for function_id: int in function_ids.slice(0, SHOWN_FUNCTIONS):
		var cost: FunctionCost = _function_costs[function_id]
		print("%10.3f %10.3f %10d  %s" % [
			_to_ms_per_frame(cost.total_seconds), _to_ms_per_frame(cost.own_seconds), cost.calls, _function_names.get(function_id, str(function_id))])


func _to_ms_per_frame(seconds: float) -> float:
	return seconds * 1000.0 / _frame_count
