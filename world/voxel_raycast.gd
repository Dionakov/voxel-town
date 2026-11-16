class_name VoxelRaycast extends RefCounted
## Voxel raycast using the Digital Differential Analyzer (DDA) algorithm.

# failsafe just in case
const MAX_ITERATIONS = 300

class Hit:
	var no_hit: bool
	var position: Vector3i
	var normal: Vector3i
	var distance: float

	static func build_no_hit() -> Hit:
		var hit: Hit = new()
		hit.no_hit = true
		return hit

	@warning_ignore("shadowed_variable")
	static func build_hit(position: Vector3i, normal: Vector3i, distance: float) -> Hit:
		var hit: Hit = new()
		hit.position = position
		hit.normal = normal
		hit.distance = distance
		return hit

	func get_neighbor_position() -> Vector3i:
		return position + normal

	func _to_string() -> String:
		return "Hit[no_hit: {no_hit}, position: {position}, normal: {normal}, distance: {distance}]".format(self)

	func equals(other: Hit) -> bool:
		return other.no_hit == no_hit and other.position == position and other.normal == normal and is_equal_approx(other.distance, distance)


static func raycast(start: Vector3, direction: Vector3, max_distance: float, hit_condition: Callable) -> Hit:
	direction = direction.normalized()
	var step: Vector3i = direction.sign()
	var new_position: Vector3i = Vector3i(start.floor())
	var distance_per_block: Vector3 = Vector3.ZERO
	var distance_to_next: Vector3 = Vector3.ZERO

	for axis: int in 3:
		if direction[axis] == 0.0:
			# The ray never crosses a wall on this axis
			distance_per_block[axis] = INF
			distance_to_next[axis] = INF
			continue
		distance_per_block[axis] = absf(1.0 / direction[axis])
		# Next wall: the far side of the current cell when moving +, its near side when moving -
		var next_wall: int = new_position[axis] + 1 if step[axis] > 0 else new_position[axis]
		distance_to_next[axis] = absf(next_wall - start[axis]) * distance_per_block[axis]

	for i: int in MAX_ITERATIONS:
		var closest_direction: int = distance_to_next.min_axis_index()
		# check if beyond reach
		if distance_to_next[closest_direction] > max_distance:
			return Hit.build_no_hit()

		var hit_normal: Vector3i
		match closest_direction:
			Vector3.Axis.AXIS_X:
				hit_normal = Vector3i.LEFT * step.x
			Vector3.Axis.AXIS_Y:
				hit_normal = Vector3i.DOWN * step.y
			Vector3.Axis.AXIS_Z:
				hit_normal = Vector3i.FORWARD * step.z
			_:
				printerr("Unknown axis ", closest_direction)
				return Hit.build_no_hit()

		new_position -= hit_normal

		if hit_condition.call(new_position):
			return Hit.build_hit(new_position, hit_normal, distance_to_next[closest_direction])

		distance_to_next[closest_direction] += distance_per_block[closest_direction]

	return Hit.build_no_hit()
