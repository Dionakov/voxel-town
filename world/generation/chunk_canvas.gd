@tool
class_name ChunkCanvas extends RefCounted
## A chunk's 18³ blocks while features are drawn over the terrain. Writes outside the 18³ array
## are dropped, so a feature can be drawn whole from any chunk it touches. Keeps air_count (the
## chunk's own air blocks, padding excluded) in step with the writes.

var blocks: PackedByteArray
var air_count: int

func _init(terrain_blocks: PackedByteArray, terrain_air_count: int) -> void:
	blocks = terrain_blocks
	air_count = terrain_air_count

func get_block(local: Vector3i) -> int:
	return BlockRegistry.AIR_ID if ChunkData.are_coords_out_of_bounds(local) else blocks[ChunkData.coords_to_index(local)]

## Writes over air only, except that an opaque block replaces a see-through one: a trunk goes
## through another tree's canopy.
func put_over_air(local: Vector3i, block_id: int) -> void:
	assert(block_id != BlockRegistry.AIR_ID, "Block id may not be air")
	if ChunkData.are_coords_out_of_bounds(local):
		return
	var index: int = ChunkData.coords_to_index(local)
	var current_id: int = blocks[index]
	if current_id == BlockRegistry.AIR_ID:
		blocks[index] = block_id
		if ChunkData.is_inside_chunk(local):
			air_count -= 1
	elif BlockRegistry.is_opaque(block_id) and not BlockRegistry.is_opaque(current_id) and not BlockRegistry.is_node_part(current_id):
		blocks[index] = block_id

## Writes whatever was there.
func force_put(local: Vector3i, block_id: int) -> void:
	assert(block_id != BlockRegistry.AIR_ID, "Block id may not be air")
	if ChunkData.are_coords_out_of_bounds(local):
		return
	var index: int = ChunkData.coords_to_index(local)
	if blocks[index] == BlockRegistry.AIR_ID and ChunkData.is_inside_chunk(local):
		air_count -= 1
	blocks[index] = block_id

## Any block, air included, except those of resource nodes.
func replace(local: Vector3i, block_id: int) -> void:
	var index: int = ChunkData.coords_to_index(local)
	if BlockRegistry.is_node_part(blocks[index]):
		return
	if block_id == BlockRegistry.AIR_ID:
		dig(local)
	else:
		force_put(local, block_id)

## Opaque blocks only, except those of resource nodes.
func replace_rock(local: Vector3i, block_id: int) -> void:
	var index: int = ChunkData.coords_to_index(local)
	if BlockRegistry.is_opaque(blocks[index]) and not BlockRegistry.is_node_part(blocks[index]):
		blocks[index] = block_id

## Leaves air, except in the blocks of resource nodes.
func dig(local: Vector3i) -> void:
	var index: int = ChunkData.coords_to_index(local)
	if blocks[index] == BlockRegistry.AIR_ID or BlockRegistry.is_node_part(blocks[index]):
		return
	blocks[index] = BlockRegistry.AIR_ID
	if ChunkData.is_inside_chunk(local):
		air_count += 1

func to_chunk_data(node_anchors: Array[Vector3i]) -> ChunkData:
	var data: ChunkData = ChunkData.new(blocks, air_count, false)
	data.node_anchors = node_anchors
	data.is_enclosed = ChunkData.compute_is_enclosed(data)
	return data
