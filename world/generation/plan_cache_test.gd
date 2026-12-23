extends GdUnitTestSuite

const MAX_PLANS: int = 3

var _built_positions: Array[Vector2i] = []

func before_test() -> void:
	_built_positions.clear()

func test_builds_a_plan_once() -> void:
	var cache: PlanCache = PlanCache.new(MAX_PLANS, _build_plan)
	var plan: TestPlan = cache.get_plan(Vector2i(1, 2))
	assert_vector(plan.position).is_equal(Vector2i(1, 2))
	assert_object(cache.get_plan(Vector2i(1, 2))).is_same(plan)
	assert_array(_built_positions).contains_exactly([Vector2i(1, 2)])

func test_keeps_a_plan_per_position() -> void:
	var cache: PlanCache = PlanCache.new(MAX_PLANS, _build_plan)
	_get_plans(cache, [0, 1, 2])
	_get_plans(cache, [0, 1, 2])
	assert_array(_built_positions).contains_exactly([Vector2i(0, 0), Vector2i(1, 0), Vector2i(2, 0)])

func test_forgets_only_the_oldest_plan_when_full() -> void:
	var cache: PlanCache = PlanCache.new(MAX_PLANS, _build_plan)
	_get_plans(cache, [0, 1, 2, 3])
	_built_positions.clear()
	_get_plans(cache, [1, 2, 3])
	assert_array(_built_positions).is_empty()
	_get_plans(cache, [0])
	assert_array(_built_positions).contains_exactly([Vector2i(0, 0)])

## Few plans for many positions, so the threads keep adding and removing plans under each other.
## Threads rather than the WorkerThreadPool, which may run them one after the other.
func test_threads_sharing_a_cache_get_the_plan_they_asked_for() -> void:
	const THREAD_COUNT: int = 4
	const REQUESTS_PER_THREAD: int = 5000
	var cache: PlanCache = PlanCache.new(MAX_PLANS, func(position: Vector2i) -> TestPlan: return TestPlan.new(position))
	var count_wrong_plans: Callable = func(step: int) -> int:
		var wrong_count: int = 0
		for request: int in REQUESTS_PER_THREAD:
			var position: Vector2i = Vector2i(request * step % (MAX_PLANS * 2), 0)
			var plan: TestPlan = cache.get_plan(position)
			if plan == null or plan.position != position:
				wrong_count += 1
		return wrong_count
	var threads: Array[Thread] = []
	for thread_index: int in THREAD_COUNT:
		var thread: Thread = Thread.new()
		thread.start(count_wrong_plans.bind(thread_index + 1))
		threads.append(thread)
	for thread: Thread in threads:
		assert_int(thread.wait_to_finish()).is_zero()

func _build_plan(position: Vector2i) -> TestPlan:
	_built_positions.append(position)
	return TestPlan.new(position)

func _get_plans(cache: PlanCache, columns: Array[int]) -> void:
	for x: int in columns:
		cache.get_plan(Vector2i(x, 0))

class TestPlan extends RefCounted:
	var position: Vector2i

	func _init(plan_position: Vector2i) -> void:
		position = plan_position
