@tool
class_name BiomeDefinition extends Resource

@export var id: int
@export var biome_value: int
@export var name: String
@export var height_curve: Curve
@export var surface_block: BlockType
@export var below_block: BlockType
@export var below_block_layers: int
@export var height_noise: FastNoiseLite = load("res://world/generation/terrain_height_noise.tres")
@export var tree_density: float
## Grows on top of surface_block, where the generator leaves air. Null = none.
@export var ground_plant: BlockType
## Chance per surface block, 0..1.
@export_range(0.0, 1.0) var ground_plant_density: float

var column_templates: Array[PackedByteArray]

func build_column_templates() -> void:  
	column_templates = []
	for g in range(-ChunkData.PAD_SIZE, _get_all_stone_height() + 1):
		var col := PackedByteArray()
		col.resize(ChunkData.DATA_SIZE)
		var d: int = maxi(g - 1, -ChunkData.PAD_SIZE)
		var s: int = maxi(d - below_block_layers, -ChunkData.PAD_SIZE)
		for y in range(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE):
			col[y + ChunkData.PAD_SIZE] = ChunkData.STONE_ID if y < s else (below_block.id if y < d else (surface_block.id if y < g else ChunkData.AIR_ID))
		column_templates.append(col)

func get_height_noise_2d(block_x: int, block_z: int) -> float:
	var raw_height_noise: float = height_noise.get_noise_2d(block_x, block_z)
	return height_curve.sample(raw_height_noise)
	
func generate(world_height: int, chunk_start_height: int, _block_x: int, _block_z: int) -> PackedByteArray:
	var g: int = clampi(world_height - chunk_start_height, -ChunkData.PAD_SIZE, _get_all_stone_height())
	return column_templates[g + ChunkData.PAD_SIZE]

func _get_all_stone_height() -> int:
	return ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE + below_block_layers + 1
