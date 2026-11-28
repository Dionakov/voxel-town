class_name ChunkQueue extends RefCounted

const JOB_POOL_SIZE: int = 4

signal average_job_duration(average_duration_us_per_type: Dictionary[ChunkJob.Type, float])

var pending_jobs: Array[ChunkJob] = []
var running_jobs: Array[ChunkJob] = []
var average_duration_window_seconds: float = 0.05
var completed_jobs_in_window: Array[ChunkJob] = []

func generate_chunk(chunk: ChunkEntry, terrain_generator: TerrainGenerator) -> void:
	chunk.state = ChunkEntry.State.GENERATING

	var job: ChunkJob.Generate = ChunkJob.Generate.new(terrain_generator)
	_queue_job(chunk, job)

func mesh_chunk(chunk: ChunkEntry, fast_pass: bool = false) -> ChunkJob.MeshNode:
	chunk.state = ChunkEntry.State.MESHING

	var job: ChunkJob.MeshNode = ChunkJob.MeshNode.new()
	_queue_job(chunk, job, fast_pass)
	return job

func generate_and_mesh_chunk(chunk: ChunkEntry, terrain_generator: TerrainGenerator) -> void:
	_queue_job(chunk, ChunkJob.GenerateAndMesh.new(terrain_generator))


func _queue_job(chunk: ChunkEntry, job: ChunkJob, fast_pass: bool = false) -> void:
	job.chunk = chunk

	if fast_pass:
		pending_jobs.push_front(job)
	else:
		pending_jobs.append(job)


func _start_jobs() -> void:
	for i in min(JOB_POOL_SIZE - running_jobs.size(), pending_jobs.size()):
		var job_to_start = pending_jobs.pop_front() as ChunkJob
		var task_id: int = WorkerThreadPool.add_task(job_to_start.measure_run, true)
		job_to_start.task_id = task_id
		running_jobs.append(job_to_start)
	
func get_completed(delta: float) -> Array[ChunkJob]:
	average_duration_window_seconds -= delta
	if average_duration_window_seconds <= 0:
		average_duration_window_seconds = 1
		if not completed_jobs_in_window.is_empty():
			var average_per_type: Dictionary[ChunkJob.Type, float] = {}
			for type: int in ChunkJob.Type.values():
				var jobs_of_type: Array[ChunkJob] = completed_jobs_in_window.filter(func(job: ChunkJob): return job.type == type)
				if not jobs_of_type.is_empty():
					average_per_type.set(type, Utils.average(jobs_of_type.map(func(job: ChunkJob): return job.duration_us)))
			average_job_duration.emit(average_per_type)
			completed_jobs_in_window.clear()
	var completed: Array[ChunkJob] = []

	for job in running_jobs:
		if WorkerThreadPool.is_task_completed(job.task_id):
			WorkerThreadPool.wait_for_task_completion(job.task_id)
			completed.append(job)
			completed_jobs_in_window.append(job)
			running_jobs.erase(job)

	_start_jobs()
	
	return completed
