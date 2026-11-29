@tool
class_name ChunkHelper extends Object

static func fill_one_cube() -> ChunkData:
	var data: ChunkData = TerrainGenerator.empty_chunk.duplicate()
	data.set_block(Vector3i(8, 8, 8), ChunkData.GRASS_ID)
	return data

static func fill_checkerboard() -> ChunkData:
	var data: ChunkData = TerrainGenerator.empty_chunk.duplicate()
	data.foreach(func(coords: Vector3i, _block: int):
		var x: int = coords.x
		var y: int = coords.y
		var z: int = coords.z

		if x % 2 != y % 2 and z % 2 == y % 2:
			data.set_block(coords, ChunkData.STONE_ID)
	)
	return data

static func fill_normal(chunk_position: Vector3i) -> ChunkData:
	return TerrainGenerator.new(3923).generate(chunk_position)

static func fill_full() -> ChunkData:
	return TerrainGenerator.stone_chunk.duplicate()
