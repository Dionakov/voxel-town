@tool
extends EditorScript

func _run() -> void:
	_test_vertex_ao()
	_build_and_print(_build_enclosed_chunk(), "Enclosed")
	_build_and_print(_build_chunk_with_no_neighbors(),  "Full without neighbors")
	_build_and_print(_build_chunk_with_single_neighbor(),  "Full with single neighbor")
	_build_and_print(_build_empty_chunk_with_no_neighbors(),  "Empty with no neighbor")
	_build_and_print(_build_chunk_with_single_neighbor_block(),  "Single neighbor block")

## Part 4, C2: [side1, side2, corner] -> AO level, all 8 combinations.
func _test_vertex_ao() -> void:
	var expected: Dictionary[Array, int] = {
		[false, false, false]: 3,
		[true, false, false]: 2,
		[false, true, false]: 2,
		[false, false, true]: 2,
		[true, false, true]: 1,
		[false, true, true]: 1,
		[true, true, false]: 0,
		[true, true, true]: 0,
	}
	var failures: int = 0
	for blocks: Array in expected:
		var level: int = FaceAo.vertex_ao(blocks[0], blocks[1], blocks[2])
		if level != expected[blocks]:
			failures += 1
			printerr("vertex_ao%s = %d, expected %d" % [blocks, level, expected[blocks]])
	print("vertex_ao: %s" % ("all 8 combinations pass" if failures == 0 else "%d FAILED" % failures))

func _build_and_print(data: ChunkData, test_case: String) -> void:
	var block_arrays: Array = ChunkMesher.build(data).blocks
	var quads: float = 0.0 if block_arrays.is_empty() else block_arrays[Mesh.ARRAY_VERTEX].size() / 6.0

	print(test_case, " chunk has %.0f faces" % quads)

func _build_enclosed_chunk() -> ChunkData:
	var blocks = PackedByteArray()
	blocks.resize(ChunkData.DATA_BLOCK_COUNT)
	blocks.fill(BlockRegistry.STONE_ID)
	return ChunkData.new(blocks, 0, true)

func _build_empty_chunk_with_no_neighbors() -> ChunkData:
	var blocks = PackedByteArray()
	blocks.resize(ChunkData.DATA_BLOCK_COUNT)
	blocks.fill(BlockRegistry.AIR_ID)
	return ChunkData.new(blocks, ChunkData.CHUNK_BLOCK_COUNT, false)

func _build_chunk_with_no_neighbors() -> ChunkData:
	var data: ChunkData = _build_empty_chunk_with_no_neighbors()

	for x in ChunkData.CHUNK_SIZE:
		for y in ChunkData.CHUNK_SIZE:
			for z in ChunkData.CHUNK_SIZE:
				data.set_block(Vector3i(x, y, z), BlockRegistry.STONE_ID)

	return data;

func _build_chunk_with_single_neighbor() -> ChunkData:
	var data = _build_chunk_with_no_neighbors()
	for y in ChunkData.CHUNK_SIZE:
		for z in ChunkData.CHUNK_SIZE:
			data.set_block(Vector3i(ChunkData.DATA_SIZE - ChunkData.PAD_SIZE - 1, y, z), BlockRegistry.STONE_ID)
	return data

func _build_chunk_with_single_neighbor_block() -> ChunkData:
	var data = _build_empty_chunk_with_no_neighbors()
	data.set_block(Vector3i(15, 5, 5), BlockRegistry.STONE_ID)
	data.set_block(Vector3i(16, 5, 5), BlockRegistry.STONE_ID)
	return data
