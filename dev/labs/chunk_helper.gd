@tool
class_name ChunkHelper extends Object

static func fill_one_cube() -> ChunkData:
	var data: ChunkData = TerrainGenerator.empty_chunk.duplicate()
	data.set_block(Vector3i(8, 8, 8), BlockRegistry.GRASS_ID)
	return data

static func fill_checkerboard() -> ChunkData:
	var data: ChunkData = TerrainGenerator.empty_chunk.duplicate()
	data.foreach(func(coords: Vector3i, _block: int):
		var x: int = coords.x
		var y: int = coords.y
		var z: int = coords.z

		if x % 2 != y % 2 and z % 2 == y % 2:
			data.set_block(coords, BlockRegistry.STONE_ID)
	)
	return data

static func fill_normal(chunk_position: Vector3i) -> ChunkData:
	return TerrainGenerator.new(3923).generate(chunk_position)

static func fill_full() -> ChunkData:
	return TerrainGenerator.stone_chunk.duplicate()

static func fill_one_block_on_floor() -> ChunkData:
	var data = fill_y(0)
	data.set_block(Vector3i(7, 1, 7), BlockRegistry.GRASS_ID)
	return data

static func fill_y(y: int, block_type: int = BlockRegistry.GRASS_ID, data: ChunkData = TerrainGenerator.empty_chunk.duplicate()) -> ChunkData:
	for x in ChunkData.CHUNK_SIZE:
		for z in ChunkData.CHUNK_SIZE:
			data.set_block(Vector3i(x, y, z), block_type)
	return data

static func fill_x(x: int, block_type: int = BlockRegistry.GRASS_ID, data: ChunkData = TerrainGenerator.empty_chunk.duplicate()) -> ChunkData:
	for y in ChunkData.CHUNK_SIZE:
		for z in ChunkData.CHUNK_SIZE:
			data.set_block(Vector3i(x, y, z), block_type)
	return data

static func fill_z(z: int, block_type: int = BlockRegistry.GRASS_ID, data: ChunkData = TerrainGenerator.empty_chunk.duplicate()) -> ChunkData:
	for x in ChunkData.CHUNK_SIZE:
		for y in ChunkData.CHUNK_SIZE:
			data.set_block(Vector3i(x, y, z), block_type)
	return data
	
static func fill_one_block_step() -> ChunkData:
	var data: ChunkData = fill_y(0)

	for x: int in 6:
		for z in ChunkData.CHUNK_SIZE:
			data.set_block(Vector3i(x, 1, 	z), BlockRegistry.GRASS_ID)

	return data

static func fill_one_block_pit() -> ChunkData:
	var data: ChunkData = fill_y(0)
	data = fill_y(1, BlockRegistry.GRASS_ID, data)
	for x: int in range(1, ChunkData.CHUNK_SIZE - 1):
		for z: int in range(1, ChunkData.CHUNK_SIZE - 1):
			data.set_block(Vector3i(x, 1, z), BlockRegistry.AIR_ID)
	return data

static func fill_inside_corner() -> ChunkData:
	var data: ChunkData = fill_y(0)
	data = fill_x(0, BlockRegistry.STONE_ID, data)
	data = fill_z(0, BlockRegistry.STONE_ID, data)
	return data

static func fill_two_block_wide_tunnel() -> ChunkData:
	var data: ChunkData = fill_y(0)
	data = fill_x(6, BlockRegistry.STONE_ID, data)
	data = fill_x(9, BlockRegistry.STONE_ID, data)
	return data

## Shapes that cross the chunk border (Part 4.4): build the lab chunk at Vector3i.ZERO and its
## +X, +Z and +X+Z neighbors from the same shape, then check the AO is continuous across the seams.
static func fill_border_crossing(chunk_position: Vector3i = Vector3i.ZERO) -> ChunkData:
	return fill_world_shape(_border_crossing_shape, chunk_position)

## Fills the whole 18³ data, padding included, from shape(world block position) -> block id, like
## TerrainGenerator.generate(): chunks built from the same shape agree on the blocks they share.
static func fill_world_shape(shape: Callable, chunk_position: Vector3i) -> ChunkData:
	var chunk_start: Vector3i = chunk_position * ChunkData.CHUNK_SIZE
	var blocks: PackedByteArray = PackedByteArray()
	blocks.resize(ChunkData.DATA_BLOCK_COUNT)
	var air_count: int = 0
	var data_range: Array = range(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE)
	for z: int in data_range:
		for x: int in data_range:
			for y: int in data_range:
				var local_position: Vector3i = Vector3i(x, y, z)
				var block_id: int = shape.call(chunk_start + local_position)
				blocks[ChunkData.coords_to_index(local_position)] = block_id
				if block_id == BlockRegistry.AIR_ID and ChunkData.is_inside_chunk(local_position):
					air_count += 1
	var data: ChunkData = ChunkData.new(blocks, air_count, false)
	data.is_enclosed = ChunkData.compute_is_enclosed(data)
	return data

## World block positions. The lab chunk is x, z in 0..15: its borders are at x = 16 and z = 16.
static func _border_crossing_shape(block_position: Vector3i) -> int:
	if block_position.y == 0:
		return BlockRegistry.GRASS_ID
	if block_position.y != 1:
		return BlockRegistry.AIR_ID
	var x: int = block_position.x
	var z: int = block_position.z
	# A wall straddling the +X border: half in the lab chunk, half in its neighbor.
	if x >= 15 and x <= 16 and z >= 2 and z <= 5:
		return BlockRegistry.STONE_ID
	# A block just across the +X border: the lab chunk only knows it from its padding.
	if x == 16 and z == 9:
		return BlockRegistry.STONE_ID
	# A block just inside the border: its AO ring spills into the +X neighbor.
	if x == 15 and z == 12:
		return BlockRegistry.STONE_ID
	# A block in the corner shared by the 4 chunks: the lab chunk only sees it in its padding's
	# corner, as the diagonal block of one vertex of its floor face at (15, 0, 15).
	if x == 16 and z == 16:
		return BlockRegistry.STONE_ID
	# A step crossing the +Z border.
	if x >= 3 and x <= 7 and z >= 14:
		return BlockRegistry.GRASS_ID
	return BlockRegistry.AIR_ID
