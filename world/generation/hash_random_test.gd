extends GdUnitTestSuite

func test_fraction_uses_the_lowest_16_bits() -> void:
	assert_float(HashRandom.get_fraction(0xABCD0000)).is_equal(0.0)
	assert_float(HashRandom.get_fraction(0xABCD8000)).is_equal(0.5)
	assert_float(HashRandom.get_fraction(0xABCDFFFF)).is_less(1.0)

func test_byte_fractions_use_one_byte_each() -> void:
	var hash_value: int = 0xFF_00_33_FF
	assert_float(HashRandom.get_byte_fraction(hash_value, 0)).is_equal(1.0)
	assert_float(HashRandom.get_byte_fraction(hash_value, 1)).is_equal_approx(0.2, 0.0001)
	assert_float(HashRandom.get_byte_fraction(hash_value, 2)).is_equal(0.0)
	assert_float(HashRandom.get_byte_fraction(hash_value, 3)).is_equal(1.0)

func test_hashed_positions_spread_evenly() -> void:
	const COLUMNS_PER_SIDE: int = 100
	var fraction_sum: float = 0.0
	var byte_fraction_sum: float = 0.0
	for x: int in COLUMNS_PER_SIDE:
		for z: int in COLUMNS_PER_SIDE:
			fraction_sum += HashRandom.get_fraction(hash(Vector2i(x, z)))
			byte_fraction_sum += HashRandom.get_byte_fraction(hash(Vector2i(x, z)), 1)
	var column_count: float = COLUMNS_PER_SIDE * COLUMNS_PER_SIDE
	assert_float(fraction_sum / column_count).is_equal_approx(0.5, 0.02)
	assert_float(byte_fraction_sum / column_count).is_equal_approx(0.5, 0.02)
