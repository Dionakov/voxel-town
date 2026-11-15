@tool
class_name ChunkData extends RefCounted

const CHUNK_SIZE: int = 16
const CHUNK_BLOCK_COUNT: int = CHUNK_SIZE * CHUNK_SIZE * CHUNK_SIZE
const AIR_ID: int = 0
const STONE_ID: int = 1
const DIRT_ID: int = 2
const GRASS_ID: int = 3

@export var blocks: PackedByteArray

func _coords_to_index(coords: Vector3i) -> int:
	return coords.x + (coords.z * CHUNK_SIZE) + (coords.y * CHUNK_SIZE * CHUNK_SIZE);

func _are_coords_out_of_bounds(coords: Vector3i) -> bool:
	return coords != coords.clampi(0, CHUNK_SIZE - 1)

static func get_size() -> int:
	return CHUNK_SIZE

func _init():
	blocks = PackedByteArray([])
	blocks.resize(CHUNK_BLOCK_COUNT)
	blocks.fill(AIR_ID)

func get_block(coords: Vector3i) -> int:
	if _are_coords_out_of_bounds(coords):
		return AIR_ID
	
	return blocks[_coords_to_index(coords)]

func set_block(coords: Vector3i, block_id: int) -> void:
	if _are_coords_out_of_bounds(coords):
		printerr("Attempted to access out of bounds block at ", coords)
		return
	
	blocks[_coords_to_index(coords)] = block_id

func foreach(callable: Callable) -> void:
	for x in range(CHUNK_SIZE):
		for y in range(CHUNK_SIZE):
			for z in range(CHUNK_SIZE):
				var coords: Vector3i = Vector3i(x, y, z)
				callable.call(coords, get_block(coords))

func map_array(callable: Callable) -> Array:
	var result = Array()

	for x in range(CHUNK_SIZE):
		for y in range(CHUNK_SIZE):
			for z in range(CHUNK_SIZE):
				var coords: Vector3i = Vector3i(x, y, z)
				result.append_array(callable.call(self, coords, get_block(coords)))

	return result

func fill_one_cube() -> void:
	set_block(Vector3.ZERO, 1)

func fill_checkerboard() -> void:
	foreach(func(coords: Vector3i, _block: int):
		var x = coords.x
		var y = coords.y
		var z = coords.z

		if x % 2 != y % 2 and z % 2 == y % 2:
			set_block(coords, STONE_ID)
	)

func fill_for_testing(chunk_position: Vector3i) -> void:
	foreach(func(coords: Vector3i, block: int):
		var world_coords = chunk_position * CHUNK_SIZE + coords;
		
		var x = coords.x
		var y = coords.y
		var z = coords.z

		var worldX = world_coords.x
		var worldZ = world_coords.z
		
		var dirt_variation: int = int(3 * sin(worldX * 0.1) + 3 * cos(worldZ * 0.1))
		var stone_y_max = 7 + dirt_variation
		var dirt_y_max = stone_y_max + 3;
		var grass_y_max = dirt_y_max + 1;
		
		if y > grass_y_max:
			block = AIR_ID
		elif y > dirt_y_max:
			block =  GRASS_ID
		elif y > stone_y_max:
			block = DIRT_ID
		else:
			block = STONE_ID
		set_block(Vector3i(x, y, z), block)
	)
