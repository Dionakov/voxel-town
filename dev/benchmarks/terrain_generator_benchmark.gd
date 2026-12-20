@tool
extends EditorScript
## Times the generator on the chunks of the snapshot test, then on one chunk repeatedly.
## Run from the script editor (File > Run), or: load(this path).run() in execute_script.

const SNAPSHOT_TEST: GDScript = preload("res://world/generation/terrain_generator_snapshot_test.gd")
const PASSES: int = 5
const SINGLE_CHUNK_RUNS: int = 500


func _run() -> void:
	run()


static func run() -> void:
	_time_snapshot_chunks()
	_time_single_chunk()


static func _time_snapshot_chunks() -> void:
	var generator: TerrainGenerator = TerrainGenerator.new(SNAPSHOT_TEST.SEED)
	var positions: Array[Vector3i] = SNAPSHOT_TEST.build_positions()
	var pass_durations: Array[int] = []
	for pass_index: int in PASSES:
		var start: int = Time.get_ticks_usec()
		for chunk_position: Vector3i in positions:
			generator.generate(chunk_position)
		pass_durations.append(Time.get_ticks_usec() - start)
	pass_durations.sort()
	var best_ms: float = pass_durations[0] / 1000.0 / positions.size()
	var median_ms: float = pass_durations[PASSES / 2] / 1000.0 / positions.size()
	print("Terrain: %d chunks, per chunk best %.3f ms, median %.3f ms" % [positions.size(), best_ms, median_ms])


static func _time_single_chunk() -> void:
	var generator: TerrainGenerator = TerrainGenerator.new(0)
	var generate: Callable = generator.generate.bind(Vector3i(0, 4, 0))
	var times: Array[int] = []
	times.resize(SINGLE_CHUNK_RUNS)
	for i: int in SINGLE_CHUNK_RUNS:
		var generated: Utils.CallDuration = Utils.duration(generate)
		times[i] = generated.us
	print("Terrain: chunk (0, 4, 0) %d times, average %.3f ms" % [SINGLE_CHUNK_RUNS, Utils.average(times) / 1000.0])


## Prints the first biome's column templates (debug aid, not run by default).
static func print_column_templates() -> void:
	TerrainGenerator.new(0) # builds the biomes' column templates
	var templates: Array[PackedByteArray] = BiomeRegistry.biomes[0].column_templates
	var output: Array[String] = []
	for h: int in templates[0].size():
		var line: String = "[b]%2d[/b] " % (h - 1)
		for v: int in templates.size():
			var block: String = "%d " % templates[v][h]
			var is_neighbor: bool = h == 0 or h == templates[0].size() - 1
			line += "[color=%s]%s[/color]" % ["red" if is_neighbor else "green", block]
		output.push_front(line)
	for line: String in output:
		print_rich(line)
