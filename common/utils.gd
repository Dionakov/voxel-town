@tool
class_name Utils extends Object

class CallDuration:
	var us: int
	var result: Variant

	@warning_ignore("shadowed_variable")
	func _init(us: int, result: Variant):
		self.us = us
		self.result = result

# Calls callable and returns the result as well as the elapsed microseconds
static func duration(callable: Callable) -> CallDuration:
	var start_time = Time.get_ticks_usec()
	var result = callable.call()
	var end_time = Time.get_ticks_usec()
	return CallDuration.new(end_time - start_time, result)


static func average(values: Array):
	return values.reduce(sum, 0) / values.size()


static func sum(accum, number):
	return accum + number
