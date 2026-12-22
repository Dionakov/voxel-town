@tool
class_name ColumnPlan extends RefCounted
## What the 9 chunks stacked at one place share: the ground under each block column (padding
## included) and the features standing on it. Built once, read by every layer, never changed after.

## Lowest corner of the chunk, in blocks. The padding starts one block before it.
var start: Vector2i
## Index: (x + PAD_SIZE) + (z + PAD_SIZE) * DATA_SIZE, with x and z local to the chunk.
var heights: PackedInt32Array = PackedInt32Array()
var biome_ids: PackedByteArray = PackedByteArray()
var min_height: int
var max_height: int
var nodes: Array[NodePlacer.NodePlan] = []
var trees: Array[TreePlacer.TreePlan] = []
## Block id by column index, on top of the surface block.
var ground_plants: Dictionary[int, int] = {}

func _init(column_start: Vector2i, shape: TerrainShape) -> void:
	start = column_start
	heights.resize(ChunkData.DATA_SIZE * ChunkData.DATA_SIZE)
	biome_ids.resize(ChunkData.DATA_SIZE * ChunkData.DATA_SIZE)
	for index: int in heights.size():
		var block: Vector2i = to_block(index)
		var biome_value: float = shape.get_biome_value(block.x, block.y)
		heights[index] = shape.get_surface_height_at(biome_value, block.x, block.y)
		biome_ids[index] = shape.get_biome_at(biome_value).id
	var sorted_heights: PackedInt32Array = heights.duplicate()
	sorted_heights.sort()
	min_height = sorted_heights[0]
	max_height = sorted_heights[-1]

func to_block(index: int) -> Vector2i:
	return start + to_local(index)

static func to_local(index: int) -> Vector2i:
	@warning_ignore("integer_division")
	return Vector2i(index % ChunkData.DATA_SIZE, index / ChunkData.DATA_SIZE) - Vector2i.ONE * ChunkData.PAD_SIZE

static func is_padding(index: int) -> bool:
	var local: Vector2i = to_local(index)
	return local != local.clampi(0, ChunkData.CHUNK_SIZE - 1)
