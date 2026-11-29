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

static func fill_one_block_on_floor() -> ChunkData:
	var data = fill_y(0)
	data.set_block(Vector3i(7, 1, 7), ChunkData.GRASS_ID)
	return data

static func fill_y(y: int, block_type: int = ChunkData.GRASS_ID, data: ChunkData = TerrainGenerator.empty_chunk.duplicate()) -> ChunkData:
	for x in ChunkData.CHUNK_SIZE:
		for z in ChunkData.CHUNK_SIZE:
			data.set_block(Vector3i(x, y, z), block_type)
	return data

static func fill_x(x: int, block_type: int = ChunkData.GRASS_ID, data: ChunkData = TerrainGenerator.empty_chunk.duplicate()) -> ChunkData:
	for y in ChunkData.CHUNK_SIZE:
		for z in ChunkData.CHUNK_SIZE:
			data.set_block(Vector3i(x, y, z), block_type)
	return data

static func fill_z(z: int, block_type: int = ChunkData.GRASS_ID, data: ChunkData = TerrainGenerator.empty_chunk.duplicate()) -> ChunkData:
	for x in ChunkData.CHUNK_SIZE:
		for y in ChunkData.CHUNK_SIZE:
			data.set_block(Vector3i(x, y, z), block_type)
	return data
	
static func fill_one_block_step() -> ChunkData:
	var data: ChunkData = fill_y(0)

	for x: int in 6:
		for z in ChunkData.CHUNK_SIZE:
			data.set_block(Vector3i(x, 1, 	z), ChunkData.GRASS_ID)

	return data

static func fill_one_block_pit() -> ChunkData:
	var data: ChunkData = fill_y(0)
	data = fill_y(1, ChunkData.GRASS_ID, data)
	for x: int in range(1, ChunkData.CHUNK_SIZE - 1):
		for z: int in range(1, ChunkData.CHUNK_SIZE - 1):
			data.set_block(Vector3i(x, 1, z), ChunkData.AIR_ID)
	return data

static func fill_inside_corner() -> ChunkData:
	var data: ChunkData = fill_y(0)
	data = fill_x(0, ChunkData.STONE_ID, data)
	data = fill_z(0, ChunkData.STONE_ID, data)
	return data

static func fill_two_block_wide_tunnel() -> ChunkData:
	var data: ChunkData = fill_y(0)
	data = fill_x(6, ChunkData.STONE_ID, data)
	data = fill_x(9, ChunkData.STONE_ID, data)
	return data
