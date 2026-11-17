@tool
extends EditorScript

const ITERATIONS: int = 20
const CHUNK_SCENE: PackedScene = preload("res://world/chunk.scn")

func _run() -> void:
	_run_single_chunk()

func _run_single_chunk() -> void:
	var fill_durations: Array[int] = []
	var mesh_durations: Array[int] = []
	var collision_durations: Array[int] = []
	var total_durations: Array[int] = []

	for i in ITERATIONS:
		var data: ChunkData = ChunkData.new()
		var fill: Callable = data.fill_for_testing.bind(Vector3i(0, 0, 0))
		fill_durations.append(Utils.duration(fill).us)

		var chunk: Chunk = CHUNK_SCENE.instantiate() as Chunk
		chunk.set_chunk_data(data) 

		var build_durations: Chunk.BuildDuration = chunk.rebuild()
		mesh_durations.append(build_durations.mesh)
		collision_durations.append(build_durations.collision)

		total_durations.append(fill_durations[i] + mesh_durations[i] + collision_durations[i])

		chunk.free()

	var avg_fill_duration = Utils.average(fill_durations)
	var avg_mesh_duration = Utils.average(mesh_durations)
	var avg_collision_duration = Utils.average(collision_durations)
	var avg_total_duration = Utils.average(total_durations)
	print("CHUNK REBUILD BENCHMARK RESULT")
	print("Iterations: ", ITERATIONS)
	print("Average fill duration: %.2fms" % (avg_fill_duration / 1000.0))
	print("Average mesh build duration: %.2fms" % (avg_mesh_duration / 1000.0))
	print("Average collision build duration: %.2fms" % (avg_collision_duration / 1000.0))
	print("Average total duration: %.2fms" % (avg_total_duration / 1000.0))
