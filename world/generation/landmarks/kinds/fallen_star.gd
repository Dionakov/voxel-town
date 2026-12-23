@tool
class_name FallenStar extends Landmark
## A crater of burnt rock with a rich ore node in the middle, among glowing crystals.

const BURNT: BlockType = preload("res://blocks/data/basalt.tres")
const SCORCHED: BlockType = preload("res://blocks/data/dark_stone.tres")
const EMBERS: BlockType = preload("res://blocks/data/magma.tres")
const CRYSTAL: BlockType = preload("res://blocks/data/glow_crystal.tres")
const EMBER_CHANCE: float = 0.06
const CRYSTAL_COUNT: int = 5

@export var radius: float = 8.5
@export var depth: int = 5
@export var rim_height: float = 1.6

func draw(plan: LandmarkPlan, rng: RandomNumberGenerator, shape: TerrainShape) -> void:
	for z: int in range(-reach, reach + 1):
		for x: int in range(-reach, reach + 1):
			var from_center: float = Vector2(x, z).length() + rng.randf_range(-0.4, 0.4)
			var ground: int = shape.get_surface_height(plan.origin.x + x, plan.origin.z + z) - plan.origin.y
			if from_center < radius:
				var middle_to_rim: float = from_center / radius
				# Squared for a rounded crater, a parabola from rim to rim, instead of a cone.
				var top: int = roundi(lerpf(-depth, ground + rim_height, middle_to_rim ** 2))
				var block: BlockType = EMBERS if rng.randf() < EMBER_CHANCE else BURNT
				plan.put_box(Vector3i(x, top, z), Vector3i(x, maxi(ground, top), z), BlockRegistry.AIR_ID)
				plan.put_box(Vector3i(x, mini(top, ground) - 2, z), Vector3i(x, top - 1, z), block.get_id())
			elif from_center < reach:
				var outside: float = (from_center - radius) / (reach - radius)
				var top: int = ground + roundi(rim_height * (1.0 - outside * 2.0))
				if outside < 0.5 or rng.randf() > outside:
					plan.put_box(Vector3i(x, ground - 1, z), Vector3i(x, maxi(top, ground) - 1, z), SCORCHED.get_id())
	var first_angle: float = rng.randf() * TAU
	for index: int in CRYSTAL_COUNT:
		var spot: Vector2i = Vector2i((Vector2.from_angle(first_angle + index * TAU / CRYSTAL_COUNT) * 3.2).round())
		plan.put_box(Vector3i(spot.x, -depth - 1, spot.y), Vector3i(spot.x, -depth + rng.randi_range(0, 2), spot.y), CRYSTAL.get_id())
	plan.node_anchors.append(plan.origin + Vector3i(0, -depth - 1, 0))
