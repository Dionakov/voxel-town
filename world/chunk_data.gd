@tool
class_name ChunkData extends RefCounted

const CHUNK_SIZE: int = 16
const PAD_SIZE: int = 1 # number of rows/cols of blocks around the chunk belonging to neighbors, per side par axis
const DATA_SIZE: int = CHUNK_SIZE + 2 * PAD_SIZE
const CHUNK_BLOCK_COUNT: int = CHUNK_SIZE * CHUNK_SIZE * CHUNK_SIZE # number of blocks belonging to the chunk
const DATA_BLOCK_COUNT: int = DATA_SIZE * DATA_SIZE * DATA_SIZE # number of blocks including neighboring chunks
const NEIGHBOR_BLOCK_COUNT: int = DATA_BLOCK_COUNT - CHUNK_BLOCK_COUNT # number of blocks belonging to the neighbors
const AIR_ID: int = 0
const STONE_ID: int = 1
const DIRT_ID: int = 2
const GRASS_ID: int = 3

@export var blocks: PackedByteArray:
	set(value):
		blocks = value
var air_count: int
var is_enclosed: bool

static func coords_to_index(coords: Vector3i) -> int:
	return coords.y + 1 + ((coords.x + 1) * DATA_SIZE) + ((coords.z + 1) * DATA_SIZE * DATA_SIZE);

static func _are_coords_out_of_bounds(coords: Vector3i) -> bool:
	return coords != coords.clampi(-PAD_SIZE, CHUNK_SIZE + PAD_SIZE - 1)

@warning_ignore("shadowed_variable")
func _init(all_blocks: PackedByteArray, air_count: int, is_enclosed: bool):
	blocks = all_blocks
	self.air_count = air_count
	self.is_enclosed = is_enclosed

func duplicate() -> ChunkData:
	return ChunkData.new(blocks.duplicate(), air_count, is_enclosed)

func is_empty() -> bool:
	return air_count == ChunkData.CHUNK_BLOCK_COUNT

static func compute_is_enclosed(chunk_data: ChunkData) -> bool:
	for x in DATA_SIZE:
		for y in DATA_SIZE:
			for z in DATA_SIZE:
				if x >= 0 and y >= 0 and z >= 0 and x < CHUNK_SIZE and y < CHUNK_SIZE and z < CHUNK_SIZE:
					continue
				var block_type = BlockRegistry.get_type(chunk_data.get_block(Vector3i(x - PAD_SIZE, y - PAD_SIZE, z - PAD_SIZE)))
				if not block_type.is_opaque:
					return false

	return true

func get_block(coords: Vector3i) -> int:
	if _are_coords_out_of_bounds(coords):
		return AIR_ID
	
	return blocks[coords_to_index(coords)]

func set_block(coords: Vector3i, block_id: int) -> void:
	if _are_coords_out_of_bounds(coords):
		printerr("Attempted to access out of bounds block at ", coords)
		return
	
	blocks[coords_to_index(coords)] = block_id

func foreach(callable: Callable) -> void:
	for z in range(CHUNK_SIZE):
		for x in range(CHUNK_SIZE):
			for y in range(CHUNK_SIZE):
				var coords: Vector3i = Vector3i(x, y, z)
				callable.call(coords, get_block(coords))
