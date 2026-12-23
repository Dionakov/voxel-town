extends GdUnitTestSuite

const REACH: int = 7
const LENGTH: int = 200

func test_a_road_runs_between_two_landmarks_but_not_through_them() -> void:
	var road: OldRoadPlacer.Road = OldRoadPlacer.Road.new(_landmark_at(0), _landmark_at(LENGTH))
	assert_float(road.get_distance_from_middle(Vector2i(REACH - 1, 0))).is_equal(INF)
	assert_float(road.get_distance_from_middle(Vector2i(LENGTH - REACH + 1, 0))).is_equal(INF)
	for x: int in range(REACH, LENGTH - REACH + 1):
		var closest: float = INF
		for z: int in range(-int(OldRoadPlacer.BEND) - 1, int(OldRoadPlacer.BEND) + 2):
			closest = minf(closest, road.get_distance_from_middle(Vector2i(x, z)))
		assert_float(closest).append_failure_message("x %d" % x).is_less(OldRoadPlacer.HALF_WIDTH)

static func _landmark_at(x: int) -> LandmarkPlan:
	var landmark: RuinedHouse = RuinedHouse.new()
	landmark.reach = REACH
	return LandmarkPlan.new(landmark, Vector3i(x, 80, 0))
