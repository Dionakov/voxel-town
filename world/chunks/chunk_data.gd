@tool
class_name ChunkData extends RefCounted

const CHUNK_SIZE: int = 16
const PAD_SIZE: int = 1 # number of rows/cols of blocks around the chunk belonging to neighbors, per side par axis
const DATA_SIZE: int = CHUNK_SIZE + 2 * PAD_SIZE
const CHUNK_BLOCK_COUNT: int = CHUNK_SIZE * CHUNK_SIZE * CHUNK_SIZE
const DATA_BLOCK_COUNT: int = DATA_SIZE * DATA_SIZE * DATA_SIZE
const NEIGHBOR_BLOCK_COUNT: int = DATA_BLOCK_COUNT - CHUNK_BLOCK_COUNT
## Index step in blocks for +1 on each axis (see coords_to_index()).
const STRIDE_Y: int = 1
const STRIDE_X: int = DATA_SIZE
const STRIDE_Z: int = DATA_SIZE * DATA_SIZE

## Every local coordinate stored along one axis, from -1 to 16.
static var coords_with_padding: Array = range(-PAD_SIZE, CHUNK_SIZE + PAD_SIZE)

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
	var data: ChunkData = ChunkData.new(all_blocks, CHUNK_BLOCK_COUNT if block_id == BlockRegistry.AIR_ID else 0, false)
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
	var all_blocks: PackedByteArray = chunk_data.blocks
	if all_blocks.count(BlockRegistry.STONE_ID) == all_blocks.size():
		return true
	var opaque: PackedByteArray = BlockRegistry.get_opaque_table()
	const LAST: int = DATA_SIZE - 1
	var column_start: int = 0
	for z: int in DATA_SIZE:
		for x: int in DATA_SIZE:
			var is_inner_column: bool = x > 0 and x < LAST and z > 0 and z < LAST
			# An inner column only has padding at its two ends.
			for y: int in range(0, DATA_SIZE, LAST if is_inner_column else 1):
				if opaque[all_blocks[column_start + y]] == 0:
					return false
			column_start += DATA_SIZE
	return true

func get_block(coords: Vector3i) -> int:
	if are_coords_out_of_bounds(coords):
		return BlockRegistry.AIR_ID
	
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
		if previous_block_id == BlockRegistry.AIR_ID:
			air_count -= 1
		elif block_id == BlockRegistry.AIR_ID:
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
