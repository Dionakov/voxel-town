extends GdUnitTestSuite

const ORIGIN: Vector3i = Vector3i(100, 90, -40)

func test_put_box_fills_both_corners_and_all_between() -> void:
	var plan: LandmarkPlan = LandmarkPlan.new(null, ORIGIN)
	plan.put_box(Vector3i(-1, 0, 0), Vector3i(1, 1, 2), BlockRegistry.STONE_ID)
	assert_int(plan.blocks.size()).is_equal(3 * 2 * 3)
	assert_bool(plan.blocks.has(ORIGIN + Vector3i(-1, 0, 0))).is_true()
	assert_bool(plan.blocks.has(ORIGIN + Vector3i(1, 1, 2))).is_true()

func test_a_support_fills_from_the_ground_to_just_under_the_offset() -> void:
	var shape: TerrainShape = TerrainShape.new(1)
	var ground: int = shape.get_surface_height(ORIGIN.x, ORIGIN.z)
	var plan: LandmarkPlan = LandmarkPlan.new(null, Vector3i(ORIGIN.x, ground + 3, ORIGIN.z))
	plan.put_support(Vector3i.ZERO, BlockRegistry.STONE_ID, shape)
	assert_array(plan.blocks.keys()).contains_exactly_in_any_order([
		Vector3i(ORIGIN.x, ground, ORIGIN.z), Vector3i(ORIGIN.x, ground + 1, ORIGIN.z), Vector3i(ORIGIN.x, ground + 2, ORIGIN.z)])
