@tool
extends EditorScript
## Times the mesher on the generated chunks of the snapshot test.
## Run from the script editor (File > Run), or: load(this path).run() in execute_script.

const SNAPSHOT_TEST: GDScript = preload("res://world/chunks/meshing/chunk_mesher_snapshot_test.gd")
const PASSES: int = 5


func _run() -> void:
	run()


static func run() -> void:
	var cases: Dictionary[String, ChunkData] = SNAPSHOT_TEST.build_cases()
	var generated: Array[String] = []
	for case_name: String in cases:
		if case_name.begins_with("gen_"):
			generated.append(case_name)
	var pass_durations: Array[int] = []
	for pass_index: int in PASSES:
		var start: int = Time.get_ticks_usec()
		for case_name: String in generated:
			SNAPSHOT_TEST.mesh(cases[case_name], SNAPSHOT_TEST.case_position(case_name))
		pass_durations.append(Time.get_ticks_usec() - start)
	pass_durations.sort()
	var best_ms: float = pass_durations[0] / 1000.0 / generated.size()
	var median_ms: float = pass_durations[PASSES / 2] / 1000.0 / generated.size()
	print("Mesher: %d generated chunks, per chunk best %.3f ms, median %.3f ms" % [generated.size(), best_ms, median_ms])
