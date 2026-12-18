@tool
extends EditorScript

const ITERATIONS: int = 20
const CHUNK_SCENE: PackedScene = preload("res://world/chunks/chunk.scn")

func _run() -> void:
	_run_single_chunk()

func _run_single_chunk() -> void:
	var fill_durations: Array[int] = []
	var build_durations: Array[int] = []
	var total_durations: Array[int] = []

	for i in ITERATIONS:
		var fill: Callable = ChunkHelper.fill_normal.bind(Vector3i(0, 3, 0))
		var fill_result = Utils.duration(fill)
		fill_durations.append(fill_result.us)

		var chunk: Chunk = CHUNK_SCENE.instantiate() as Chunk
		var build = chunk.rebuild.bind(fill_result.result)
		var build_result = Utils.duration(build)
		build_durations.append(build_result.us)

		total_durations.append(build_durations[i] + fill_durations[i])

		chunk.free()

	var avg_fill_duration = Utils.average(fill_durations)
	var avg_build_duration = Utils.average(build_durations)
	var avg_total_duration = Utils.average(total_durations)
	print("CHUNK REBUILD BENCHMARK RESULT")
	print("Iterations: ", ITERATIONS)
	print("Average fill duration: %.2fms" % (avg_fill_duration / 1000.0))
	print("Average build duration: %.2fms" % (avg_build_duration / 1000.0))
	print("Average total duration: %.2fms" % (avg_total_duration / 1000.0))
