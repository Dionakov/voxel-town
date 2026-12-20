@tool
class_name BiomeDefinition extends Resource

@export var id: int
@export var biome_value: int
@export var name: String
@export var height_curve: Curve
## Optional. How much of height_curve applies, from the biome's border (0) to its core (1);
## the rest is edge_height. Lets a tall biome meet a flat one without a cliff. Null = all of it.
@export var rise_curve: Curve
@export var edge_height: float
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
	column_templates = _build_column_templates_with(surface_block.id, below_block.id)

func _build_column_templates_with(surface_id: int, below_id: int) -> Array[PackedByteArray]:
	var templates: Array[PackedByteArray] = []
	for g in range(-ChunkData.PAD_SIZE, _get_all_stone_height() + 1):
		var col := PackedByteArray()
		col.resize(ChunkData.DATA_SIZE)
		var d: int = maxi(g - 1, -ChunkData.PAD_SIZE)
		var s: int = maxi(d - below_block_layers, -ChunkData.PAD_SIZE)
		for y in range(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE):
			col[y + ChunkData.PAD_SIZE] = ChunkData.STONE_ID if y < s else (below_id if y < d else (surface_id if y < g else ChunkData.AIR_ID))
		templates.append(col)
	return templates

## at_biome_value: the column's biome value, which tells how deep inside this biome it is.
func get_height(raw_height_noise: float, at_biome_value: float) -> float:
	var height: float = height_curve.sample(raw_height_noise)
	if rise_curve == null:
		return height
	var core: float = clampf(1.0 - absf(at_biome_value - biome_value) * 2.0, 0.0, 1.0)
	return lerpf(edge_height, height, rise_curve.sample(core))

func allows_tree_at(_surface_height: int) -> bool:
	return true

func generate(world_height: int, chunk_start_height: int, block_x: int, block_z: int) -> PackedByteArray:
	var g: int = clampi(world_height - chunk_start_height, -ChunkData.PAD_SIZE, _get_all_stone_height())
	return _get_column_templates(world_height, block_x, block_z)[g + ChunkData.PAD_SIZE]

func _get_column_templates(_world_height: int, _block_x: int, _block_z: int) -> Array[PackedByteArray]:
	return column_templates

func _get_all_stone_height() -> int:
	return ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE + below_block_layers + 1
