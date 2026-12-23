extends GdUnitTestSuite

func test_a_tint_changes_the_color_but_not_the_brightness() -> void:
	var sky: DaySky = auto_free(DaySky.new())
	sky.tint = Color(1.0, 0.5, 0.25)
	var night: Color = sky._apply_tint(Color(0.0, 0.0, 0.1), 1.0)
	assert_float(night.r).is_equal_approx(0.1, 0.001)
	assert_float(night.g).is_equal_approx(0.05, 0.001)
	assert_bool(sky._apply_tint(Color.SKY_BLUE, 0.0).is_equal_approx(Color.SKY_BLUE)).is_true()
