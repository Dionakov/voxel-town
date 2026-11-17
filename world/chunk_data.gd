@tool
class_name ChunkData extends RefCounted

const CHUNK_SIZE: int = 16
const CHUNK_BLOCK_COUNT: int = CHUNK_SIZE * CHUNK_SIZE * CHUNK_SIZE
const AIR_ID: int = 0
const STONE_ID: int = 1
const DIRT_ID: int = 2
const GRASS_ID: int = 3

@export var blocks: PackedByteArray
var air_count: int

static func coords_to_index(coords: Vector3i) -> int:
	return coords.y + (coords.x * CHUNK_SIZE) + (coords.z * CHUNK_SIZE * CHUNK_SIZE);

static func _are_coords_out_of_bounds(coords: Vector3i) -> bool:
	return coords != coords.clampi(0, CHUNK_SIZE - 1)

static func get_size() -> int:
	return CHUNK_SIZE

@warning_ignore("shadowed_variable")
func _init(all_blocks: PackedByteArray, air_count: int):
	blocks = all_blocks
	self.air_count = air_count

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

func map_array(callable: Callable) -> Array:
	var result = Array()

	for z in range(CHUNK_SIZE):
		for x in range(CHUNK_SIZE):
			for y in range(CHUNK_SIZE):
				var coords: Vector3i = Vector3i(x, y, z)
				result.append_array(callable.call(self, coords, get_block(coords)))

	return result
