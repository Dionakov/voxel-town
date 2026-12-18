@abstract class_name ChunkJob extends RefCounted

## GENERATE_AND_MESH loads a chunk; MESH rebuilds it after an edit.
enum Type { GENERATE_AND_MESH, MESH }

## Rules: the worker only reads the job's inputs (set before it starts, never changed after)
## and only writes the job's outputs. The main thread reads the outputs only after
## wait_for_task_completion(), so no Mutex is needed.

var type: Type
var task_id: int = -1
## Set on the main thread when handed to the pool (or run, without threads).
var is_started: bool = false
## Only position is read on the worker (it never changes). Everything else stays on the main thread.
var chunk: ChunkEntry
var chunk_position: Vector3i
## Player edits: started immediately, ahead of the queue.
var is_high_priority: bool = false
## Debug: sleep at the end of run(), to make races easy to reproduce (see World.artificial_job_delay_ms).
var artificial_delay_ms: int = 0
var duration_us: int

# Outputs. Plain data only: the main thread turns them into a mesh, a shape and a node.
var result_data: ChunkData
## Surface arrays from ChunkMesher.build_arrays(); empty = nothing to draw.
var result_arrays: Array = []
## ChunkEntry.version the result was built from.
var data_version: int = 0

@abstract func run() -> void

func measure_run() -> void:
	var start_time: int = Time.get_ticks_usec()
	run()
	if artificial_delay_ms > 0:
		OS.delay_msec(artificial_delay_ms)
	duration_us = Time.get_ticks_usec() - start_time

func is_cancelled() -> bool:
	return chunk.is_unloaded

## For a result that will never be applied. Results are plain data, so there's nothing to free.
func discard() -> void:
	result_arrays = []
	result_data = null

## Re-mesh after an edit.
class MeshNode extends ChunkJob:
	## Snapshot taken on the main thread when the job is queued.
	var _data: ChunkData

	func _init(chunk_data: ChunkData, version: int):
		type = Type.MESH
		_data = chunk_data
		data_version = version

	func run() -> void:
		# The edit may have made the chunk empty or enclosed: no arrays = remove the old node.
		if _data.needs_mesh():
			result_arrays = ChunkMesher.new(_data).build_arrays()

## Loads a chunk: generates and meshes in one go. Possible because the generator also fills the
## padding, so no neighbor has to be loaded first. Chunks with nothing to draw are only generated.
class GenerateAndMesh extends ChunkJob:
	var terrain_generator: TerrainGenerator
	## Snapshot from ChunkMap.get_edits_around(), taken on the main thread when queued.
	var edits_around: Dictionary[Vector3i, Dictionary]

	@warning_ignore("shadowed_variable")
	func _init(terrain_generator: TerrainGenerator, edits_around: Dictionary[Vector3i, Dictionary]):
		type = Type.GENERATE_AND_MESH
		self.terrain_generator = terrain_generator
		self.edits_around = edits_around

	func run() -> void:
		result_data = terrain_generator.generate(chunk_position)
		if not edits_around.is_empty():
			# generate() may return the shared empty_chunk / stone_chunk: edit our own copy.
			result_data = result_data.duplicate()
			ChunkMap.apply_edits(result_data, edits_around)
		if result_data.needs_mesh():
			result_arrays = ChunkMesher.new(result_data).build_arrays()
