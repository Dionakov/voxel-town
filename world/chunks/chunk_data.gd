@tool
class_name ChunkData extends RefCounted

const CHUNK_SIZE: int = 16
const PAD_SIZE: int = 1 # number of rows/cols of blocks around the chunk belonging to neighbors, per side par axis
const DATA_SIZE: int = CHUNK_SIZE + 2 * PAD_SIZE
const CHUNK_BLOCK_COUNT: int = CHUNK_SIZE * CHUNK_SIZE * CHUNK_SIZE
const DATA_BLOCK_COUNT: int = DATA_SIZE * DATA_SIZE * DATA_SIZE
const NEIGHBOR_BLOCK_COUNT: int = DATA_BLOCK_COUNT - CHUNK_BLOCK_COUNT
const AIR_ID: int = 0
const STONE_ID: int = 1
const DIRT_ID: int = 2
const GRASS_ID: int = 3
const LOG_ID: int = 6
const LEAVES_ID: int = 7
const NODE_FILLER_ID: int = 8
## Index step in blocks for +1 on each axis (see coords_to_index()).
const STRIDE_Y: int = 1
const STRIDE_X: int = DATA_SIZE
const STRIDE_Z: int = DATA_SIZE * DATA_SIZE

@export var blocks: PackedByteArray
## Number of air blocks inside the chunk (padding not included). Kept up to date by set_block().
var air_count: int
## True when every padding block is opaque: nothing inside can be seen, so there is nothing to mesh.
var is_enclosed: bool
## Local positions of the resource node anchors inside the chunk (not the padding): the chunk
## that owns the anchor shows the boulder. Set by the generator, never changed after.
var node_anchors: Array[Vector3i] = []

static func coords_to_index(coords: Vector3i) -> int:
	return coords.y + 1 + ((coords.x + 1) * DATA_SIZE) + ((coords.z + 1) * DATA_SIZE * DATA_SIZE);

## How far apart, in blocks, two blocks offset by this many blocks are.
static func index_offset(offset: Vector3i) -> int:
	return offset.x * STRIDE_X + offset.y * STRIDE_Y + offset.z * STRIDE_Z

static func are_coords_out_of_bounds(coords: Vector3i) -> bool:
	return coords != coords.clampi(-PAD_SIZE, CHUNK_SIZE + PAD_SIZE - 1)

## True for the chunk's own blocks, false for the padding (blocks owned by neighbors).
static func is_inside_chunk(coords: Vector3i) -> bool:
	return coords == coords.clampi(0, CHUNK_SIZE - 1)

@warning_ignore("shadowed_variable")
func _init(all_blocks: PackedByteArray, air_count: int, is_enclosed: bool):
	blocks = all_blocks
	self.air_count = air_count
	self.is_enclosed = is_enclosed

static func filled_with(block_id: int) -> ChunkData:
	var all_blocks: PackedByteArray = PackedByteArray()
	all_blocks.resize(DATA_BLOCK_COUNT)
	all_blocks.fill(block_id)
	var data: ChunkData = ChunkData.new(all_blocks, CHUNK_BLOCK_COUNT if block_id == AIR_ID else 0, false)
	data.is_enclosed = compute_is_enclosed(data)
	return data

func duplicate() -> ChunkData:
	var copy: ChunkData = ChunkData.new(blocks.duplicate(), air_count, is_enclosed)
	copy.node_anchors = node_anchors.duplicate()
	return copy

func is_empty() -> bool:
	return air_count == ChunkData.CHUNK_BLOCK_COUNT

func needs_mesh() -> bool:
	return not is_empty() and not is_enclosed

## Walks the padding shell only (the 6 faces, edges and corners around the chunk).
static func compute_is_enclosed(chunk_data: ChunkData) -> bool:
	var data_range: Array = range(-PAD_SIZE, CHUNK_SIZE + PAD_SIZE)
	for z: int in data_range:
		for x: int in data_range:
			var is_inner_column: bool = x >= 0 and x < CHUNK_SIZE and z >= 0 and z < CHUNK_SIZE
			for y: int in data_range:
				if is_inner_column and y >= 0 and y < CHUNK_SIZE:
					continue
				if not BlockRegistry.is_opaque(chunk_data.get_block(Vector3i(x, y, z))):
					return false

	return true

func get_block(coords: Vector3i) -> int:
	if are_coords_out_of_bounds(coords):
		return AIR_ID
	
	return blocks[coords_to_index(coords)]

func set_block(coords: Vector3i, block_id: int) -> void:
	if are_coords_out_of_bounds(coords):
		printerr("Attempted to access out of bounds block at ", coords)
		return

	var index: int = coords_to_index(coords)
	var previous_block_id: int = blocks[index]
	if previous_block_id == block_id:
		return
	blocks[index] = block_id

	if is_inside_chunk(coords):
		if previous_block_id == AIR_ID:
			air_count -= 1
		elif block_id == AIR_ID:
			air_count += 1
	else:
		# Only the padding decides is_enclosed.
		if not BlockRegistry.is_opaque(block_id):
			is_enclosed = false
		elif not is_enclosed:
			is_enclosed = compute_is_enclosed(self)

func foreach(callable: Callable) -> void:
	for z in range(CHUNK_SIZE):
		for x in range(CHUNK_SIZE):
			for y in range(CHUNK_SIZE):
				var coords: Vector3i = Vector3i(x, y, z)
				callable.call(coords, get_block(coords))
