@tool
class_name ColumnPlanCache extends RefCounted
## Keeps the last plans, so the 9 chunks of a column don't each plan it again. Several workers use
## it at once: two may build the same plan, which wastes a little time but gives the same result.

const MAX_PLANS: int = 64

var _build: Callable
var _plans: Dictionary[Vector2i, ColumnPlan] = {}
var _mutex: Mutex = Mutex.new()

## build(column_start: Vector2i) -> ColumnPlan
func _init(build: Callable) -> void:
	_build = build

func get_plan(column_start: Vector2i) -> ColumnPlan:
	_mutex.lock()
	var plan: ColumnPlan = _plans.get(column_start)
	_mutex.unlock()
	if plan:
		return plan
	plan = _build.call(column_start)
	_mutex.lock()
	# Dictionaries keep insertion order: the first key is the oldest plan.
	if _plans.size() >= MAX_PLANS:
		_plans.erase(_plans.keys()[0])
	_plans[column_start] = plan
	_mutex.unlock()
	return plan
