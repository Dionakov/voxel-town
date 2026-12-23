@tool
class_name GiantBones extends Landmark
## The skeleton of a huge animal, half buried: a skull, a spine and arching ribs.

const BONE: BlockType = preload("res://blocks/data/limestone_block.tres")
const HALF_LENGTH: int = 9
const RIB_SPACING: int = 3
const RIB_RADIUS: float = 5.0
const LOST_RIB_CHANCE: float = 0.2

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, _shape: TerrainShape) -> void:
	var is_along_x: bool = rng.randf() < 0.5
	for along: int in range(-HALF_LENGTH, HALF_LENGTH + 1):
		# Ribs and spine get smaller towards the tail.
		var size: float = lerpf(0.45, 1.0, (along + HALF_LENGTH) / (HALF_LENGTH * 2.0))
		var spine_y: int = roundi(RIB_RADIUS * size)
		_put_bone(plan, Vector3i(along, spine_y, 0), is_along_x)
		if posmod(along, RIB_SPACING) != 0:
			continue
		_put_bone(plan, Vector3i(along, spine_y + 1, 0), is_along_x)
		for side: int in [-1, 1]:
			if rng.randf() > LOST_RIB_CHANCE:
				_draw_rib(plan, along, side, RIB_RADIUS * size, is_along_x)
	_draw_skull(plan, HALF_LENGTH + 1, is_along_x)

## A quarter circle from the spine down into the ground.
func _draw_rib(plan: LandmarkPlan, along: int, side: int, radius: float, is_along_x: bool) -> void:
	var step_count: int = ceili(radius * 2.5)
	for step: int in step_count + 1:
		var angle: float = step / float(step_count) * PI * 0.62
		_put_bone(plan, Vector3i(along, roundi(cos(angle) * radius), side * roundi(sin(angle) * radius)), is_along_x)

func _draw_skull(plan: LandmarkPlan, first: int, is_along_x: bool) -> void:
	for along: int in range(first, first + 4):
		var half_width: int = 2 if along < first + 3 else 1
		for y: int in range(0, 5):
			for side: int in range(-half_width, half_width + 1):
				var is_eye: bool = y == 3 and absi(side) == half_width and along == first + 1
				var is_mouth: bool = y == 1 and along > first + 1
				if not is_eye and not is_mouth:
					_put_bone(plan, Vector3i(along, y, side), is_along_x)

func _put_bone(plan: LandmarkPlan, offset: Vector3i, is_along_x: bool) -> void:
	plan.put(offset if is_along_x else Vector3i(offset.z, offset.y, offset.x), BONE.get_id())
