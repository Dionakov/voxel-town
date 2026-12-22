@tool
class_name SunkenTemple extends LakeLandmark
## Rows of pillars on a stone floor, some broken, some still above the water.

const HALF_LENGTH: int = 9
const HALF_WIDTH: int = 5
const BLOCKS_BETWEEN_PILLARS: int = 3
const ROOF_ABOVE_WATER: int = 3
const LIGHT: BlockType = preload("res://blocks/data/glow_crystal.tres")

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	var is_along_x: bool = rng.randf() < 0.5
	var roof: int = RiverCarver.WATER_LEVEL + ROOF_ABOVE_WATER - plan.origin.y
	for along: int in range(-HALF_LENGTH, HALF_LENGTH + 1):
		for side: int in range(-HALF_WIDTH, HALF_WIDTH + 1):
			var spot: Vector3i = Shipwreck.turn(Vector3i(along, 0, side), is_along_x)
			plan.put_support(spot + Vector3i.UP, RuinedHouse.pick_brick(rng), shape)
			var is_pillar: bool = absi(side) == HALF_WIDTH - 1 and posmod(along + HALF_LENGTH - 1, BLOCKS_BETWEEN_PILLARS + 1) == 0
			if is_pillar:
				_draw_pillar(plan, spot + Vector3i.UP, roof, rng)
	plan.put_box(Vector3i(0, 1, 0), Vector3i(0, 2, 0), BlockRegistry.STONE_ID)
	plan.put(Vector3i(0, 3, 0), LIGHT.get_id())

func _draw_pillar(plan: LandmarkPlan, foot: Vector3i, roof: int, rng: RandomNumberGenerator) -> void:
	var is_whole: bool = rng.randf() < 0.5
	var top: int = roof if is_whole else rng.randi_range(2, roof - 1)
	plan.put_box(foot, Vector3i(foot.x, top, foot.z), RuinedHouse.pick_brick(rng))
	if is_whole:
		plan.put_box(Vector3i(foot.x - 1, top + 1, foot.z - 1), Vector3i(foot.x + 1, top + 1, foot.z + 1), RuinedHouse.pick_brick(rng))
