@tool
class_name SnowyTop extends BiomeDefinition

@export var height_threshold: int = 85
var snow_block: BlockType = preload("res://blocks/data/snow.tres")


func generate(world_height: int, chunk_start_height: int, block_x: int, block_z: int) -> PackedByteArray:
	var column: PackedByteArray = super.generate(world_height, chunk_start_height, block_x, block_z)

	var local_height: int = world_height - chunk_start_height
	var wobbled_height_threshold: float = roundf(height_threshold + (sin((block_x + block_z) / 100.0) * 3))
	if world_height >= wobbled_height_threshold and local_height < ChunkData.DATA_SIZE:
		var clamped_local_height: int = clampi(local_height, 0, ChunkData.DATA_SIZE + below_block_layers - 1)
		var has_top_block: bool = clamped_local_height == local_height
		if has_top_block:
			column = column.duplicate()
			column[local_height] = snow_block.id
	return column
