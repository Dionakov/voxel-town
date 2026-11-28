class_name WorldCoords extends Object
## Conversions between the kinds of positions in the world:
## - world position (Vector3, meters): where a node is
## - block position (Vector3i): the block at (x, y, z) fills the cube from (x, y, z) to (x + 1, y + 1, z + 1)
## - chunk position (Vector3i): which chunk, counted in chunks
## - local position (Vector3i, 0 to CHUNK_SIZE - 1): where a block is inside its chunk
## Always floor, never truncate: x = -0.3 is block -1, chunk -1, local 15.

static func world_to_block(world_position: Vector3) -> Vector3i:
	return Vector3i(world_position.floor())

static func world_to_chunk(world_position: Vector3) -> Vector3i:
	return block_to_chunk(world_to_block(world_position))

static func world_to_local(world_position: Vector3) -> Vector3i:
	return block_to_local(world_to_block(world_position))

static func block_to_chunk(block_position: Vector3i) -> Vector3i:
	return Vector3i((Vector3(block_position) / ChunkData.CHUNK_SIZE).floor())

static func block_to_local(block_position: Vector3i) -> Vector3i:
	return Vector3i(
		posmod(block_position.x, ChunkData.CHUNK_SIZE),
		posmod(block_position.y, ChunkData.CHUNK_SIZE),
		posmod(block_position.z, ChunkData.CHUNK_SIZE)
	)

## The chunk's first block (its corner with the smallest coordinates).
static func chunk_to_block(chunk_position: Vector3i) -> Vector3i:
	return chunk_position * ChunkData.CHUNK_SIZE
