@tool
class_name SnowyTop extends BiomeDefinition

@export var height_threshold: int = 85
var snow_block: BlockType = preload("res://blocks/data/snow.tres")


func get_column(surface_height: int, chunk_start_y: int, block_x: int, block_z: int) -> PackedByteArray:
	var column: PackedByteArray = super.get_column(surface_height, chunk_start_y, block_x, block_z)
	var wobbled_threshold: float = roundf(height_threshold + (sin((block_x + block_z) / 100.0) * 3))
	if surface_height < wobbled_threshold:
		return column
	var top_block_index: int = surface_height - 1 - chunk_start_y + ChunkData.PAD_SIZE
	if top_block_index >= 0 and top_block_index < ChunkData.DATA_SIZE:
		column = column.duplicate()
		column[top_block_index] = snow_block.id
	return column
