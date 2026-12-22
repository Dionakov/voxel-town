extends GdUnitTestSuite

const SEEDS: Array[int] = [1, 42, 3293283]


func test_every_cave_ends_at_a_node_on_solid_ground() -> void:
	for noise_seed: int in SEEDS:
		var generator: TerrainGenerator = TerrainGenerator.new(noise_seed)
		var caves: Array[CavePlacer.CavePlan] = _find_caves(noise_seed, 3)
		assert_int(caves.size()).is_greater(3)
		for cave: CavePlacer.CavePlan in caves:
			for node: NodePlacer.NodePlan in cave.nodes:
				assert_int(_get_block(generator, node.anchor)).append_failure_message("seed %d, node %s" % [noise_seed, node.anchor]).is_equal(node.block_id)
				assert_int(_get_block(generator, node.anchor + Vector3i(0, 2, 0))).is_equal(BlockRegistry.AIR_ID)
				assert_bool(BlockRegistry.is_opaque(_get_block(generator, node.anchor + Vector3i.DOWN))).is_true()


func test_caves_stay_within_reach_of_their_cell() -> void:
	for noise_seed: int in SEEDS:
		for cave: CavePlacer.CavePlan in _find_caves(noise_seed, 8):
			var entrance: Vector3 = cave.bubbles[0].center
			for bubble: CavePlacer.Bubble in cave.bubbles:
				var reached: float = Vector2(bubble.center.x - entrance.x, bubble.center.z - entrance.z).length() + bubble.radius
				assert_float(reached).is_less(float(CavePlacer.MAX_REACH))


func test_neighbor_chunks_agree_around_caves() -> void:
	var generator: TerrainGenerator = TerrainGenerator.new(42)
	for cave: CavePlacer.CavePlan in _find_caves(42, 2):
		var chunk: Vector3i = WorldCoords.block_to_chunk(cave.nodes[0].anchor)
		var here: ChunkData = generator.generate(chunk)
		for side: Vector3i in [Vector3i.RIGHT, Vector3i.UP, Vector3i.BACK]:
			var beside: ChunkData = generator.generate(chunk + side)
			for a: int in ChunkData.CHUNK_SIZE:
				for b: int in ChunkData.CHUNK_SIZE:
					var on_border: Vector3i = Vector3i(a, b, 0) if side == Vector3i.BACK else (Vector3i(0, a, b) if side == Vector3i.RIGHT else Vector3i(a, 0, b))
					assert_int(here.get_block(on_border + side * ChunkData.CHUNK_SIZE)).is_equal(beside.get_block(on_border))


func _find_caves(noise_seed: int, cells_around: int) -> Array[CavePlacer.CavePlan]:
	var shape: TerrainShape = TerrainShape.new(noise_seed)
	var placer: CavePlacer = CavePlacer.new(noise_seed, shape, NodePlacer.new(noise_seed, shape))
	var caves: Array[CavePlacer.CavePlan] = []
	for cell_z: int in range(-cells_around, cells_around + 1):
		for cell_x: int in range(-cells_around, cells_around + 1):
			var cave: CavePlacer.CavePlan = placer.get_cave(Vector2i(cell_x, cell_z))
			if not cave.bubbles.is_empty():
				caves.append(cave)
	return caves


func _get_block(generator: TerrainGenerator, block: Vector3i) -> int:
	return generator.generate(WorldCoords.block_to_chunk(block)).get_block(WorldCoords.block_to_local(block))


func test_cave_only_kinds_are_never_on_the_surface() -> void:
	for biome: BiomeDefinition in BiomeRegistry.biomes:
		for kind: StringName in biome.weight_by_node_kind:
			assert_bool(BlockRegistry.get_node_block(kind, ResourceNodeType.Purity.PURE).resource_node.is_cave_only).is_false()
	var cave_only_count: int = 0
	for cave: CavePlacer.CavePlan in _find_caves(42, 8):
		for node: NodePlacer.NodePlan in cave.nodes:
			if BlockRegistry.get_type(node.block_id).resource_node.is_cave_only:
				cave_only_count += 1
	assert_int(cave_only_count).is_greater(0)
