extends GdUnitTestSuite

const STONE = BlockRegistry.STONE_ID


## [side1, side2, corner] -> AO level.
func test_vertex_ao(side1: bool, side2: bool, corner: bool, expected: int, test_parameters: Array = [
	[false, false, false, 3],
	[true, false, false, 2],
	[false, true, false, 2],
	[false, false, true, 2],
	[true, false, true, 1],
	[false, true, true, 1],
	[true, true, false, 0],
	[true, true, true, 0],
]) -> void:
	assert_int(FaceAo.vertex_ao(side1, side2, corner)).is_equal(expected)


func test_enclosed_chunk_has_no_faces() -> void:
	assert_int(_face_count(ChunkData.filled_with(STONE))).is_zero()


func test_empty_chunk_has_no_faces() -> void:
	assert_int(_face_count(ChunkData.filled_with(BlockRegistry.AIR_ID))).is_zero()


func test_full_chunk_without_neighbors_shows_its_6_sides() -> void:
	assert_int(_face_count(_full_chunk())).is_equal(6 * 16 * 16)


func test_full_neighbor_hides_the_side_it_touches() -> void:
	var data: ChunkData = _full_chunk()
	for y: int in ChunkData.CHUNK_SIZE:
		for z: int in ChunkData.CHUNK_SIZE:
			data.set_block(Vector3i(ChunkData.CHUNK_SIZE, y, z), STONE)
	assert_int(_face_count(data)).is_equal(5 * 16 * 16)


func test_block_against_a_neighbor_block_hides_that_face() -> void:
	var data: ChunkData = ChunkData.filled_with(BlockRegistry.AIR_ID)
	data.set_block(Vector3i(15, 5, 5), STONE)
	data.set_block(Vector3i(16, 5, 5), STONE)
	assert_int(_face_count(data)).is_equal(5)


func test_two_leaf_blocks_share_the_face_between_them() -> void:
	var data: ChunkData = ChunkData.filled_with(BlockRegistry.AIR_ID)
	data.set_block(Vector3i(4, 4, 4), BlockRegistry.LEAVES_ID)
	for direction: Vector3i in [Vector3i.RIGHT, Vector3i.UP, Vector3i.BACK]:
		data.set_block(Vector3i(4, 4, 4) + direction, BlockRegistry.LEAVES_ID)
		assert_int(_face_count(data)).append_failure_message(str(direction)).is_equal(11)
		data.set_block(Vector3i(4, 4, 4) + direction, BlockRegistry.AIR_ID)


func _full_chunk() -> ChunkData:
	var data: ChunkData = ChunkData.filled_with(BlockRegistry.AIR_ID)
	for x: int in ChunkData.CHUNK_SIZE:
		for y: int in ChunkData.CHUNK_SIZE:
			for z: int in ChunkData.CHUNK_SIZE:
				data.set_block(Vector3i(x, y, z), STONE)
	return data


func _face_count(data: ChunkData) -> int:
	var block_arrays: Array = ChunkMesher.build(data).blocks
	if block_arrays.is_empty():
		return 0
	var vertices: PackedVector3Array = block_arrays[Mesh.ARRAY_VERTEX]
	@warning_ignore("integer_division")
	return vertices.size() / 6


func test_water_draws_its_surface_and_hides_faces_between_water_blocks() -> void:
	var data: ChunkData = ChunkData.filled_with(BlockRegistry.AIR_ID)
	data.set_block(Vector3i(4, 4, 4), BlockRegistry.WATER_ID)
	data.set_block(Vector3i(5, 4, 4), BlockRegistry.WATER_ID)
	var surfaces: ChunkSurfaces = ChunkMesher.build(data)
	assert_array(surfaces.blocks).is_empty()
	var vertices: PackedVector3Array = surfaces.water[Mesh.ARRAY_VERTEX]
	assert_int(vertices.size()).is_equal(10 * 6)
	for vertex: Vector3 in vertices:
		assert_float(vertex.y).is_less_equal(4.0 + WaterEmitter.SURFACE_HEIGHT + 0.001)
