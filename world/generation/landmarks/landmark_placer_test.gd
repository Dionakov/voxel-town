extends GdUnitTestSuite

const SEEDS: Array[int] = [1, 42, 3293283]
const CELLS_AROUND: int = 8


func test_landmarks_stay_within_their_reach() -> void:
	for noise_seed: int in SEEDS:
		for plan: LandmarkPlan in _find_landmarks(noise_seed):
			for block: Vector3i in plan.blocks:
				var offset: Vector3i = (block - plan.origin).abs()
				assert_int(maxi(offset.x, offset.z)).append_failure_message("%s, seed %d" % [plan.landmark.name, noise_seed]).is_less_equal(plan.landmark.reach)


func test_landmarks_fit_under_the_top_of_the_world() -> void:
	for noise_seed: int in SEEDS:
		for plan: LandmarkPlan in _find_landmarks(noise_seed):
			for block: Vector3i in plan.blocks:
				assert_int(block.y).append_failure_message(plan.landmark.name).is_between(0, World.WORLD_HEIGHT * ChunkData.CHUNK_SIZE - 1)


func test_every_landmark_can_be_found() -> void:
	var found: Dictionary[String, bool] = {}
	for noise_seed: int in SEEDS:
		for plan: LandmarkPlan in _find_landmarks(noise_seed):
			found[plan.landmark.name] = true
	for landmark: Landmark in LandmarkRegistry.landmarks:
		assert_bool(found.has(landmark.name)).append_failure_message(landmark.name).is_true()


func test_landmarks_name_real_biomes() -> void:
	var names: Array = BiomeRegistry.biomes.map(func(biome: BiomeDefinition) -> String: return biome.name)
	for landmark: Landmark in LandmarkRegistry.landmarks:
		assert_bool(landmark.biomes.any(func(biome_name: String) -> bool: return names.has(biome_name))) \
			.append_failure_message(landmark.name).is_true()


func _find_landmarks(noise_seed: int) -> Array[LandmarkPlan]:
	var shape: TerrainShape = TerrainShape.new(noise_seed)
	var placer: LandmarkPlacer = LandmarkPlacer.new(noise_seed, shape, NodePlacer.new(noise_seed, shape))
	var landmarks: Array[LandmarkPlan] = []
	for cell_z: int in range(-CELLS_AROUND, CELLS_AROUND + 1):
		for cell_x: int in range(-CELLS_AROUND, CELLS_AROUND + 1):
			var plan: LandmarkPlan = placer.get_landmark_or_null(Vector2i(cell_x, cell_z))
			if plan:
				landmarks.append(plan)
	return landmarks


func test_the_ore_of_a_landmark_is_whole_in_the_world() -> void:
	var generator: TerrainGenerator = TerrainGenerator.new(42)
	var anchor_count: int = 0
	for plan: LandmarkPlan in _find_landmarks(42):
		for anchor: Vector3i in plan.node_anchors:
			anchor_count += 1
			var chunk: ChunkData = generator.generate(WorldCoords.block_to_chunk(anchor))
			assert_array(chunk.node_anchors).append_failure_message(plan.landmark.name).contains([WorldCoords.block_to_local(anchor)])
			for cell: Vector3i in NodeFootprint.get_cells(anchor):
				var block_id: int = generator.generate(WorldCoords.block_to_chunk(cell)).get_block(WorldCoords.block_to_local(cell))
				assert_bool(BlockRegistry.is_node_part(block_id)).append_failure_message("%s, %s" % [plan.landmark.name, cell]).is_true()
	assert_int(anchor_count).is_greater(0)


func test_a_landmark_is_found_from_its_center_to_its_reach() -> void:
	var shape: TerrainShape = TerrainShape.new(42)
	var placer: LandmarkPlacer = LandmarkPlacer.new(42, shape, NodePlacer.new(42, shape))
	for plan: LandmarkPlan in _find_landmarks(42):
		var center: Vector2i = Vector2i(plan.origin.x, plan.origin.z)
		assert_object(placer.find_at(center)).append_failure_message(plan.landmark.name).is_not_null()
		var outside: LandmarkPlan = placer.find_at(center + Vector2i.RIGHT * (plan.landmark.reach + 1))
		assert_bool(outside != null and outside.origin == plan.origin).append_failure_message(plan.landmark.name).is_false()
