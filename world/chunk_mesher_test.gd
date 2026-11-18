@tool
extends EditorScript

func _run() -> void:
	_build_and_print(_build_enclosed_chunk(), "Enclosed")
	_build_and_print(_build_chunk_with_no_neighbors(),  "Full without neighbors")
	_build_and_print(_build_chunk_with_single_neighbor(),  "Full with single neighbor")
	_build_and_print(_build_empty_chunk_with_no_neighbors(),  "Empty with no neighbor")
	_build_and_print(_build_chunk_with_single_neighbor_block(),  "Single neighbor block")

func _build_and_print(data: ChunkData, test_case: String) -> void:
	var mesher: ChunkMesher = ChunkMesher.new(data)
	var mesh: ArrayMesh = mesher.build_mesh()
	var quads: float = mesh.get_faces().size() / 6.0

	print(test_case, " chunk has %.0f faces" % quads)

func _build_enclosed_chunk() -> ChunkData:
	var blocks = PackedByteArray()
	blocks.resize(ChunkData.DATA_BLOCK_COUNT)
	blocks.fill(ChunkData.STONE_ID)
	return ChunkData.new(blocks, 0)

func _build_empty_chunk_with_no_neighbors() -> ChunkData:
	var blocks = PackedByteArray()
	blocks.resize(ChunkData.DATA_BLOCK_COUNT)
	blocks.fill(ChunkData.AIR_ID)
	return ChunkData.new(blocks, 0)

func _build_chunk_with_no_neighbors() -> ChunkData:
	var blocks = PackedByteArray()
	blocks.resize(ChunkData.DATA_BLOCK_COUNT)
	blocks.fill(ChunkData.AIR_ID)
	var data = ChunkData.new(blocks, ChunkData.CHUNK_BLOCK_COUNT)

	for x in ChunkData.CHUNK_SIZE:
		for y in ChunkData.CHUNK_SIZE:
			for z in ChunkData.CHUNK_SIZE:
				data.set_block(Vector3(x, y, z), ChunkData.STONE_ID)

	return data;

func _build_chunk_with_single_neighbor() -> ChunkData:
	var data = _build_chunk_with_no_neighbors()
	for y in ChunkData.CHUNK_SIZE:
		for z in ChunkData.CHUNK_SIZE:
			data.set_block(Vector3(ChunkData.DATA_SIZE - ChunkData.PAD_SIZE - 1, y, z), ChunkData.STONE_ID)
	return data

func _build_chunk_with_single_neighbor_block() -> ChunkData:
	var data = _build_empty_chunk_with_no_neighbors()
	data.set_block(Vector3i(15, 5, 5), ChunkData.STONE_ID)
	data.set_block(Vector3i(16, 5, 5), ChunkData.STONE_ID)
	return data
