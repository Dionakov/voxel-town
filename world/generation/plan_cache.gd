@tool
class_name PlanCache extends RefCounted
## Keeps the last plans, so neighboring chunks don't each make them again. Several workers use it
## at once: two may build the same plan, which wastes a little time but gives the same result.

var _build: Callable
var _max_plans: int
var _plans: Dictionary[Vector2i, RefCounted] = {}
var _mutex: Mutex = Mutex.new()

## build(position: Vector2i) -> RefCounted, always the same for a position.
func _init(max_plans: int, build: Callable) -> void:
	_max_plans = max_plans
	_build = build

func get_plan(position: Vector2i) -> RefCounted:
	_mutex.lock()
	var plan: RefCounted = _plans.get(position)
	_mutex.unlock()
	if plan:
		return plan
	plan = _build.call(position)
	_mutex.lock()
	# Dictionaries keep insertion order: the first key is the oldest plan.
	if _plans.size() >= _max_plans:
		_plans.erase(_plans.keys()[0])
	_plans[position] = plan
	_mutex.unlock()
	return plan
