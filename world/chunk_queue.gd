class_name ChunkQueue extends RefCounted

## Our own queue in front of the WorkerThreadPool: jobs handed to the pool can't be cancelled
## or reordered, so only a few are in flight and the rest wait here, where we can drop them.

const STATS_WINDOW_SECONDS: float = 1.0

## Emitted every STATS_WINDOW_SECONDS. Rates are measured (jobs completed per second), not 1 / duration.
signal job_stats(average_duration_us_per_type: Dictionary[ChunkJob.Type, float], completed_per_second_per_type: Dictionary[ChunkJob.Type, float])

## About 2 per worker, so a worker never waits for the next frame's top-up. Keeps 2 cores for main + render.
var max_jobs_in_flight: int = maxi(2, (OS.get_processor_count() - 2) * 2)
## Off: jobs run on the main thread, in get_completed(). Same code, no threads: if a bug goes away, it's a race.
var use_threads: bool = true
## Without threads: main-thread time spent running jobs per frame.
var main_thread_budget_usec: int = 8000
var artificial_delay_ms: int = 0

## Waiting jobs, nearest first. May contain jobs already started or cancelled: they're skipped
## when popped, which is cheaper than removing them from a long array.
var pending_jobs: Array[ChunkJob] = []
## Edits, without threads (with threads they start immediately).
var _high_priority_pending: Array[ChunkJob] = []
var running_jobs: Array[ChunkJob] = []
var _stats_window_left_seconds: float = STATS_WINDOW_SECONDS
var _completed_in_window: Array[ChunkJob] = []

## Loads a new chunk. Waits in the queue, nearest first. edits_around: see ChunkMap.get_edits_around().
func generate_and_mesh_chunk(chunk: ChunkEntry, terrain_generator: TerrainGenerator, edits_around: Dictionary[Vector3i, Dictionary]) -> void:
	chunk.state = ChunkEntry.State.GENERATING
	_queue_job(chunk, ChunkJob.GenerateAndMesh.new(terrain_generator, edits_around))

## Re-mesh after an edit: high priority, starts immediately. The chunk stays READY, so the old
## mesh and collision stay until the new ones arrive. The ChunkData snapshot and its version
## are captured now, on the main thread.
func remesh_chunk(chunk: ChunkEntry) -> void:
	_queue_job(chunk, ChunkJob.MeshNode.new(chunk.data, chunk.version), true)

func get_pending_count() -> int:
	return pending_jobs.size() + _high_priority_pending.size()

func get_running_count() -> int:
	return running_jobs.size()

## Replaces the waiting jobs with ordered_jobs (nearest first, from the World's scan of the
## loaded area). Jobs left out (chunks unloaded, or now outside the preload circle) are dropped;
## an entry still in range keeps its queued_job, so the next scan queues it again.
## Without this, chunks queued on a border crossing wait behind every older, farther job.
func replace_pending(ordered_jobs: Array[ChunkJob]) -> void:
	pending_jobs = ordered_jobs

## Call before freeing the World: running tasks still use the jobs' objects.
func wait_for_all() -> void:
	for job: ChunkJob in running_jobs:
		WorkerThreadPool.wait_for_task_completion(job.task_id)
		job.discard()
	running_jobs.clear()
	pending_jobs.clear()
	_high_priority_pending.clear()

## Takes the next job to run, skipping the ones already started or cancelled. Null if none.
func _pop_next_job() -> ChunkJob:
	while not _high_priority_pending.is_empty():
		var job: ChunkJob = _high_priority_pending.pop_front()
		if not job.is_cancelled():
			return job
	while not pending_jobs.is_empty():
		var job: ChunkJob = pending_jobs.pop_front()
		if not job.is_started and not job.is_cancelled():
			return job
	return null

func _mark_started(job: ChunkJob) -> void:
	job.is_started = true
	if job.chunk.queued_job == job:
		job.chunk.queued_job = null

func _queue_job(chunk: ChunkEntry, job: ChunkJob, high_priority: bool = false) -> void:
	job.chunk = chunk
	job.chunk_position = chunk.position
	job.is_high_priority = high_priority
	job.artificial_delay_ms = artificial_delay_ms

	if high_priority:
		# Edits must feel instant: don't wait for a free slot.
		if use_threads:
			_start_job(job)
		else:
			_high_priority_pending.append(job)
	else:
		chunk.queued_job = job
		pending_jobs.append(job)

func _start_job(job: ChunkJob) -> void:
	_mark_started(job)
	job.task_id = WorkerThreadPool.add_task(job.measure_run, job.is_high_priority, "Chunk job")
	running_jobs.append(job)

func _start_jobs() -> void:
	while running_jobs.size() < max_jobs_in_flight:
		var job: ChunkJob = _pop_next_job()
		if job == null:
			return
		_start_job(job)

func get_completed(delta: float) -> Array[ChunkJob]:
	_update_stats(delta)
	var completed: Array[ChunkJob] = []

	if use_threads:
		# Rebuilt instead of erase() while iterating, which skips the element after each removal.
		var still_running: Array[ChunkJob] = []
		for job: ChunkJob in running_jobs:
			if WorkerThreadPool.is_task_completed(job.task_id):
				# Instant here, but required once per task, and it's what makes the worker's writes visible.
				WorkerThreadPool.wait_for_task_completion(job.task_id)
				completed.append(job)
			else:
				still_running.append(job)
		running_jobs = still_running
		_start_jobs()
	else:
		var start_usec: int = Time.get_ticks_usec()
		while Time.get_ticks_usec() - start_usec < main_thread_budget_usec:
			var job: ChunkJob = _pop_next_job()
			if job == null:
				break
			_mark_started(job)
			job.measure_run()
			completed.append(job)

	_completed_in_window.append_array(completed)
	return completed

func _update_stats(delta: float) -> void:
	_stats_window_left_seconds -= delta
	if _stats_window_left_seconds > 0.0:
		return
	var elapsed_seconds: float = STATS_WINDOW_SECONDS - _stats_window_left_seconds
	_stats_window_left_seconds = STATS_WINDOW_SECONDS

	var total_us_per_type: Dictionary[ChunkJob.Type, int] = {}
	var count_per_type: Dictionary[ChunkJob.Type, int] = {}
	for job: ChunkJob in _completed_in_window:
		total_us_per_type[job.type] = total_us_per_type.get(job.type, 0) + job.duration_us
		count_per_type[job.type] = count_per_type.get(job.type, 0) + 1
	_completed_in_window.clear()

	var average_us_per_type: Dictionary[ChunkJob.Type, float] = {}
	var per_second_per_type: Dictionary[ChunkJob.Type, float] = {}
	for type: ChunkJob.Type in count_per_type:
		average_us_per_type[type] = float(total_us_per_type[type]) / count_per_type[type]
		per_second_per_type[type] = count_per_type[type] / elapsed_seconds
	job_stats.emit(average_us_per_type, per_second_per_type)
