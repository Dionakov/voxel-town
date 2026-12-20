class_name TimeOfDay extends Node

signal day_changed(old: int, new: int)

const DEBUG_SPEED_UP_RATIO: int = 60
const DEBUG_ADVANCE_TIME_DELTA: float = 1.0 / 24

@export var day: int = 1:
	set(value):
		if value != day:
			day_changed.emit(day, value)
			day = value
@export var time_of_day: float = 0
@export var day_length_seconds: int = 45 * 60
@export var speed_multiplier: float = 1
@export var is_frozen: bool = false

## For the save: plain data.
func export_data() -> Dictionary:
	return {"day": day, "time_of_day": time_of_day}

func import_data(data: Dictionary) -> void:
	day = int(data.get("day", 1))
	time_of_day = float(data.get("time_of_day", 0.0))

func get_formatted_time() -> String:
	var scaled_time: float = time_of_day * 24
	var hours: int = floori(scaled_time)
	var minutes: int = floori((scaled_time - hours) * 60)
	return "%02d:%02d" % [hours, minutes]

func _physics_process(delta: float) -> void:
	if is_frozen:
		return
	
	var time_of_day_delta: float = delta / day_length_seconds * speed_multiplier
	if Input.is_action_pressed("debug_speed_up_time"):
		time_of_day_delta *= DEBUG_SPEED_UP_RATIO
	_advance_time(time_of_day_delta)

func _advance_time(time_of_day_delta: float) -> void:
	time_of_day += time_of_day_delta
	var days_passed: int = floori(time_of_day)
	time_of_day -= days_passed
	day += days_passed

func _input(event: InputEvent) -> void:
	if event.is_action_pressed("debug_advance_time"):
		_advance_time(DEBUG_ADVANCE_TIME_DELTA)
	if event.is_action_pressed("debug_freeze_time"):
		is_frozen = not is_frozen
