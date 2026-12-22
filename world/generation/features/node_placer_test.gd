extends GdUnitTestSuite
## The placement rules of docs/design/resource_nodes.md, part E.

const SEEDS: Array[int] = [0, 1, 42, 3293283, 987654321, 4294967295]
## Cells per side, enough for the random shares to settle.
const SAMPLE_CELLS: int = 60


func test_starters_are_iron_copper_and_coal_near_the_center() -> void:
	for noise_seed: int in range(100):
		var starters: Array[NodePlacer.NodePlan] = _placer(noise_seed).get_starters()
		var kinds: Array[StringName] = []
		for starter: NodePlacer.NodePlan in starters:
			var node_type: ResourceNodeType = _node_type(starter)
			kinds.append(node_type.kind)
			assert_int(node_type.purity).append_failure_message("seed %d" % noise_seed).is_not_equal(ResourceNodeType.Purity.PURE)
			for cell: Vector3i in NodeFootprint.get_cells(starter.anchor):
				assert_float(Vector2(cell.x, cell.z).length()).append_failure_message("seed %d" % noise_seed).is_between(30.0, 80.0)
		assert_array(kinds).contains_exactly_in_any_order([&"iron", &"copper", &"coal"])


func test_starters_are_spread_around_the_center() -> void:
	for noise_seed: int in range(100):
		var starters: Array[NodePlacer.NodePlan] = _placer(noise_seed).get_starters()
		for index: int in starters.size():
			var angle: float = Vector2(starters[index].get_column()).angle()
			var next_angle: float = Vector2(starters[(index + 1) % starters.size()].get_column()).angle()
			# 120° ± 20° each, plus a little for rounding to whole blocks.
			assert_float(rad_to_deg(absf(angle_difference(angle, next_angle)))) \
				.append_failure_message("seed %d" % noise_seed).is_between(77.0, 163.0)


func test_nodes_are_at_least_8_blocks_apart() -> void:
	for noise_seed: int in SEEDS:
		var placer: NodePlacer = _placer(noise_seed)
		var nodes: Array[NodePlacer.NodePlan] = _plan_cells(placer, 12)
		nodes.append_array(placer.get_starters())
		for index: int in nodes.size():
			for other: int in range(index + 1, nodes.size()):
				assert_float(nodes[index].get_column().distance_to(nodes[other].get_column())) \
					.append_failure_message("seed %d" % noise_seed).is_greater_equal(8.0)


func test_a_third_of_the_cells_have_a_node_of_equally_common_kinds() -> void:
	var nodes: Array[NodePlacer.NodePlan] = _plan_cells(_placer(42), SAMPLE_CELLS)
	assert_float(nodes.size() / float(SAMPLE_CELLS * SAMPLE_CELLS)).is_between(0.32, 0.38)
	var count_by_kind: Dictionary[StringName, int] = {}
	for node: NodePlacer.NodePlan in nodes:
		var kind: StringName = _node_type(node).kind
		count_by_kind[kind] = count_by_kind.get(kind, 0) + 1
	assert_array(count_by_kind.keys()).contains_exactly_in_any_order([&"coal", &"iron", &"copper", &"limestone"])
	for kind: StringName in count_by_kind:
		assert_float(count_by_kind[kind] / float(nodes.size())).append_failure_message(kind).is_between(0.2, 0.3)


func test_every_biome_has_the_same_weights() -> void:
	for biome: BiomeDefinition in BiomeRegistry.biomes:
		assert_dict(biome.node_weights).append_failure_message(biome.name) \
			.is_equal({&"coal": 25, &"iron": 25, &"copper": 25, &"limestone": 25})


func test_purity_improves_with_distance(distance: float, expected: Array, test_parameters: Array = [
	[0.0, [50.0, 40.0, 10.0]],
	[500.0, [35.0, 42.5, 22.5]],
	[1000.0, [20.0, 45.0, 35.0]],
	[5000.0, [20.0, 45.0, 35.0]],
]) -> void:
	assert_array(Array(NodePlacer.get_purity_weights(distance))).is_equal(expected)


func test_pick_weighted(roll: float, expected: int, test_parameters: Array = [
	[0.0, 0],
	[0.49, 0],
	[0.5, 2], # the weight of 0 in between is never picked
	[0.99, 2],
	[1.0, 2], # randf() includes 1
]) -> void:
	assert_int(NodePlacer.pick_weighted(PackedFloat32Array([50.0, 0.0, 50.0]), roll)).is_equal(expected)


## rises: how much the ground rises across each spot's footprint.
func test_pick_spot_avoids_steep_ground(rises: Array, expected: int, test_parameters: Array = [
	[[0, 0, 0, 0], 0], # all flat: the first
	[[1, 0, 0, 0], 0], # 1 block is flat enough
	[[2, 5, 1, 0], 2], # the first one flat enough, not the flattest
	[[4, 3, 2, 6], 2], # none: the flattest
	[[3, 2, 2, 3], 1], # a tie: the first
]) -> void:
	# Spots 10 blocks apart on x; the ground steps up in the footprint's second column.
	var spots: Array[Vector2i] = []
	for index: int in rises.size():
		spots.append(Vector2i(index * 10, 0))
	var get_height: Callable = func(x: int, _z: int) -> int:
		return 70 + (rises[floori(x / 10.0)] if x % 10 == 1 else 0)
	assert_vector(NodePlacer.pick_spot(spots, get_height)).is_equal(spots[expected])


func test_the_ground_rarely_buries_a_boulder() -> void:
	var shape: TerrainShape = TerrainShape.new(42)
	var nodes: Array[NodePlacer.NodePlan] = _plan_cells(NodePlacer.new(42, shape), SAMPLE_CELLS)
	var buried_count: int = 0
	for node: NodePlacer.NodePlan in nodes:
		var highest: int = 0
		for cell: Vector3i in NodeFootprint.get_cells(node.anchor):
			highest = maxi(highest, shape.get_surface_height(cell.x, cell.z))
		# The anchor's layer replaces the lowest column's top block.
		if highest - (node.anchor.y + 1) > NodePlacer.MAX_GROUND_RISE:
			buried_count += 1
	assert_float(buried_count / float(nodes.size())).is_less(0.03)


## The chunks around each starter: every block two neighbors both store must be the same.
func test_neighbor_chunks_agree() -> void:
	for noise_seed: int in [42, 3293283]:
		var generator: TerrainGenerator = TerrainGenerator.new(noise_seed)
		for starter: NodePlacer.NodePlan in _placer(noise_seed).get_starters():
			var center: Vector3i = WorldCoords.block_to_chunk(starter.anchor)
			var chunks: Dictionary[Vector3i, ChunkData] = {}
			for offset: Vector3i in _offsets_around():
				chunks[center + offset] = generator.generate(center + offset)
			for offset: Vector3i in _offsets_around():
				assert_int(_count_mismatches(chunks[center], chunks[center + offset], offset)) \
					.append_failure_message("seed %d, chunk %s, neighbor %s" % [noise_seed, center, offset]).is_zero()


func test_a_node_is_whole_in_the_world_and_listed_once() -> void:
	for noise_seed: int in SEEDS:
		var generator: TerrainGenerator = TerrainGenerator.new(noise_seed)
		var placer: NodePlacer = _placer(noise_seed)
		var nodes: Array[NodePlacer.NodePlan] = _plan_cells(placer, 4)
		nodes.append_array(placer.get_starters())
		for node: NodePlacer.NodePlan in nodes:
			var listed_count: int = 0
			var chunks: Dictionary[Vector3i, ChunkData] = {}
			for cell: Vector3i in NodeFootprint.get_cells(node.anchor):
				var chunk_position: Vector3i = WorldCoords.block_to_chunk(cell)
				if not chunks.has(chunk_position):
					chunks[chunk_position] = generator.generate(chunk_position)
					listed_count += chunks[chunk_position].node_anchors.count(node.anchor - WorldCoords.chunk_to_block(chunk_position))
				var expected_id: int = node.block_id if cell == node.anchor else BlockRegistry.NODE_FILLER_ID
				assert_int(chunks[chunk_position].get_block(WorldCoords.block_to_local(cell))).is_equal(expected_id)
			assert_int(listed_count).append_failure_message("seed %d, node %s" % [noise_seed, node.anchor]).is_equal(1)


## Trunks keep 3 blocks away from nodes; every other tree is the one the seed gave before nodes.
func test_trees_keep_clear_of_nodes_and_dont_move() -> void:
	var removed_count: int = 0
	for noise_seed: int in SEEDS:
		var shape: TerrainShape = TerrainShape.new(noise_seed)
		var placer: NodePlacer = NodePlacer.new(noise_seed, shape)
		var trees: TreePlacer = TreePlacer.new(noise_seed, shape)
		var no_nodes: Array[NodePlacer.NodePlan] = []
		for node: NodePlacer.NodePlan in _plan_cells(placer, 6):
			var chunk_start: Vector3i = WorldCoords.chunk_to_block(WorldCoords.block_to_chunk(node.anchor))
			var nodes: Array[NodePlacer.NodePlan] = placer.plan_near_chunk(chunk_start, TreePlacer.REACH + TreePlacer.NODE_CLEARANCE)
			var trunks: Array[Vector2i] = _find_trunks(trees, chunk_start, nodes)
			for trunk: Vector2i in _find_trunks(trees, chunk_start, no_nodes):
				var is_clear: bool = nodes.all(func(near: NodePlacer.NodePlan) -> bool: return not near.is_column_within(trunk, 3))
				assert_bool(trunks.has(trunk)).append_failure_message("seed %d, trunk %s" % [noise_seed, trunk]).is_equal(is_clear)
				if not is_clear:
					removed_count += 1
	assert_int(removed_count).append_failure_message("no tree near a node: this test proves nothing").is_greater(0)


func test_is_column_within() -> void:
	var node: NodePlacer.NodePlan = NodePlacer.NodePlan.new(Vector3i(10, 64, 20), 0)
	assert_bool(node.is_column_within(Vector2i(7, 17), 3)).is_true()
	assert_bool(node.is_column_within(Vector2i(6, 20), 3)).is_false()
	# The footprint is 2 wide: its far side is at 11 and 21.
	assert_bool(node.is_column_within(Vector2i(14, 24), 3)).is_true()
	assert_bool(node.is_column_within(Vector2i(15, 20), 3)).is_false()


func test_find_nearest_matches_a_full_search() -> void:
	var placer: NodePlacer = _placer(42)
	var nodes: Array[NodePlacer.NodePlan] = _plan_cells(placer, 40)
	nodes.append_array(placer.get_starters())
	for column: Vector2i in [Vector2i(6, 6), Vector2i(-300, 120), Vector2i(410, -388)]:
		var smallest_distance: float = INF
		for node: NodePlacer.NodePlan in nodes:
			smallest_distance = minf(smallest_distance, node.get_column().distance_to(column))
		assert_float(placer.find_nearest(column).get_column().distance_to(column)).is_equal(smallest_distance)


## An old save can hold edits where a node now stands: the node wins, the other edits stay.
func test_saved_edits_on_a_node_are_dropped() -> void:
	var node: NodePlacer.NodePlan = _placer(42).get_starters()[0]
	var chunk_position: Vector3i = WorldCoords.block_to_chunk(node.anchor)
	var data: ChunkData = TerrainGenerator.new(42).generate(chunk_position).duplicate()
	var on_node: Vector3i = WorldCoords.block_to_local(node.anchor)
	var beside: Vector3i = Vector3i(posmod(on_node.x + 8, 16), on_node.y, on_node.z)
	var edits: Dictionary = {
		ChunkMap.local_to_edit_index(on_node): BlockRegistry.AIR_ID,
		ChunkMap.local_to_edit_index(beside): BlockRegistry.LOG_ID,
	}
	ChunkMap.apply_edits(data, {Vector3i.ZERO: edits} as Dictionary[Vector3i, Dictionary])
	assert_int(data.get_block(on_node)).is_equal(node.block_id)
	assert_int(data.get_block(beside)).is_equal(BlockRegistry.LOG_ID)


func _placer(noise_seed: int) -> NodePlacer:
	return NodePlacer.new(noise_seed, TerrainShape.new(noise_seed))


func _node_type(node: NodePlacer.NodePlan) -> ResourceNodeType:
	return BlockRegistry.get_type(node.block_id).resource_node


## The nodes of a square of cells centered on the world center.
func _plan_cells(placer: NodePlacer, cells_per_side: int) -> Array[NodePlacer.NodePlan]:
	var nodes: Array[NodePlacer.NodePlan] = []
	var first: int = -floori(cells_per_side / 2.0)
	for cell_z: int in range(first, first + cells_per_side):
		for cell_x: int in range(first, first + cells_per_side):
			var node: NodePlacer.NodePlan = placer.plan_cell(Vector2i(cell_x, cell_z))
			if node:
				nodes.append(node)
	return nodes


func _offsets_around() -> Array[Vector3i]:
	var offsets: Array[Vector3i] = []
	for x: int in range(-1, 2):
		for y: int in range(-1, 2):
			for z: int in range(-1, 2):
				offsets.append(Vector3i(x, y, z))
	return offsets


## Blocks both chunks store (padding included) with different ids. offset: from a to b, in chunks.
func _count_mismatches(a: ChunkData, b: ChunkData, offset: Vector3i) -> int:
	var count: int = 0
	var stored: Array = range(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE)
	for x: int in stored:
		for y: int in stored:
			for z: int in stored:
				var in_a: Vector3i = Vector3i(x, y, z)
				var in_b: Vector3i = in_a - offset * ChunkData.CHUNK_SIZE
				if not ChunkData.are_coords_out_of_bounds(in_b) and a.get_block(in_a) != b.get_block(in_b):
					count += 1
	return count


## Columns with a log, drawing only the trees, over layers of chunks that cover any height.
func _find_trunks(trees: TreePlacer, chunk_start: Vector3i, nodes: Array[NodePlacer.NodePlan]) -> Array[Vector2i]:
	var trunks: Array[Vector2i] = []
	for layer: int in range(3, 9):
		var layer_start: Vector3i = Vector3i(chunk_start.x, layer * ChunkData.CHUNK_SIZE, chunk_start.z)
		var air: PackedByteArray = PackedByteArray()
		air.resize(ChunkData.DATA_BLOCK_COUNT)
		var canvas: ChunkCanvas = ChunkCanvas.new(air, ChunkData.CHUNK_BLOCK_COUNT)
		trees.place(canvas, layer_start, nodes)
		var index: int = canvas.blocks.find(BlockRegistry.LOG_ID)
		while index >= 0:
			@warning_ignore("integer_division")
			var local: Vector2i = Vector2i(index / ChunkData.STRIDE_X % ChunkData.DATA_SIZE, index / ChunkData.STRIDE_Z) - Vector2i.ONE
			var column: Vector2i = local + Vector2i(chunk_start.x, chunk_start.z)
			if not trunks.has(column):
				trunks.append(column)
			index = canvas.blocks.find(BlockRegistry.LOG_ID, index + 1)
	return trunks
