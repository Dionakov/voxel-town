class_name ChunkQueue extends RefCounted

const JOB_POOL_SIZE: int = 4

var pending_jobs: Array[ChunkJob] = []
var running_jobs: Array[ChunkJob] = []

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
	# Check if not a duplicate
	#for i in range(pending_jobs.size() - 1, 0, -1):
#		if pending_jobs[i].chunk.position == chunk.position:
#			if pending_jobs[i].get_class() == job.get_class():
#				return
#			break
	
	job.chunk = chunk

	#var pending_jobs_count = pending_jobs.filter(func(j): return j.chunk.position == chunk.position).size()
	#if pending_jobs_count > 0:
	#	printerr("There are already %d pending_jobs of type %s for chunk %s" % [pending_jobs_count, job.get_class(), chunk.position])
	
	if fast_pass:
		pending_jobs.push_front(job)
	else:
		pending_jobs.append(job)

func _start_jobs() -> void:
	for i in min(JOB_POOL_SIZE - running_jobs.size(), pending_jobs.size()):
		var job_to_start = pending_jobs.pop_front() as ChunkJob
		var task_id: int = WorkerThreadPool.add_task(job_to_start.run, true)
		job_to_start.task_id = task_id
		running_jobs.append(job_to_start)
	
func get_completed() -> Array[ChunkJob]:
	var completed: Array[ChunkJob] = []

	for job in running_jobs:
		if WorkerThreadPool.is_task_completed(job.task_id):
			WorkerThreadPool.wait_for_task_completion(job.task_id)
			completed.append(job)
			running_jobs.erase(job)

	_start_jobs()
	
	return completed
