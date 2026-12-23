@tool
class_name ColumnPlan extends RefCounted
## What the 9 chunks stacked at one place share: the ground under each block column (padding
## included) and the features standing on it. Built once, read by every layer, never changed after.

## Lowest corner of the chunk, in blocks. The padding starts one block before it.
var start: Vector2i
## Index: (x + PAD_SIZE) + (z + PAD_SIZE) * DATA_SIZE, with x and z local to the chunk.
var heights: PackedInt32Array = PackedInt32Array()
var biome_ids: PackedByteArray = PackedByteArray()
## Every block below this y is stone, nodes aside.
var lowest_non_stone: int = Terrain.MAX_SURFACE_HEIGHT
var max_height: int
var nodes: Array[NodePlacer.NodePlan] = []
var trees: Array[TreePlacer.TreePlan] = []
var landmarks: Array[LandmarkPlan] = []
## The blocks of those landmarks in this column, by world position.
var landmark_blocks: Dictionary[Vector3i, int] = {}
var highest_landmark_block: int = 0
var landmark_nodes: Array[NodePlacer.NodePlan] = []
## Block id by column index, instead of the surface block.
var ground_patches: Dictionary[int, int] = {}
var roads: Array[OldRoadPlacer.Road] = []
## Column indices whose surface block is an old road.
var road_columns: Dictionary[int, bool] = {}
## Block id by column index, on top of the surface block.
var ground_plants: Dictionary[int, int] = {}

func _init(column_start: Vector2i, shape: TerrainShape) -> void:
	start = column_start
	heights.resize(ChunkData.DATA_SIZE * ChunkData.DATA_SIZE)
	biome_ids.resize(ChunkData.DATA_SIZE * ChunkData.DATA_SIZE)
	for index: int in heights.size():
		var block: Vector2i = to_block(index)
		var height_and_biome: Vector2i = shape.sample(block.x, block.y)
		heights[index] = height_and_biome.x
		biome_ids[index] = height_and_biome.y
		max_height = maxi(max_height, height_and_biome.x)
		lowest_non_stone = mini(lowest_non_stone, BiomeRegistry.get_biome(height_and_biome.y).get_lowest_non_stone(height_and_biome.x))

func get_height(local_x: int, local_z: int) -> int:
	return heights[to_index(local_x, local_z)]

static func to_index(local_x: int, local_z: int) -> int:
	return local_x + ChunkData.PAD_SIZE + (local_z + ChunkData.PAD_SIZE) * ChunkData.DATA_SIZE

func to_block(index: int) -> Vector2i:
	return start + to_local(index)

static func to_local(index: int) -> Vector2i:
	@warning_ignore("integer_division")
	return Vector2i(index % ChunkData.DATA_SIZE, index / ChunkData.DATA_SIZE) - Vector2i.ONE * ChunkData.PAD_SIZE

static func is_padding(index: int) -> bool:
	var local: Vector2i = to_local(index)
	return local != local.clampi(0, ChunkData.CHUNK_SIZE - 1)
