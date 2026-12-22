@tool
class_name BiomeDefinition extends Resource

## Unique, but gaps are fine: a biome can be removed by deleting its file.
@export var id: int
## Row of TerrainShape's biome grid, from mountains (0) to lowlands (3).
@export_range(0, 3) var landform: int
## Columns of the grid in that row, from frozen (0) to hot (4). Empty = every column no other
## biome claims: exactly one biome per landform must leave it empty.
@export var climates: Array[int] = []
@export var name: String
## The world center is placed in one of these.
@export var is_good_start: bool = false
@export var height_curve: Curve
## Optional. How much of height_curve applies, from the biome's border (0) to its core (1);
## the rest is edge_height. Lets a tall biome meet a flat one without a cliff. Null = all of it.
@export var rise_curve: Curve
@export var edge_height: float
@export var surface_block: BlockType
@export var below_block: BlockType
@export var below_block_layers: int
## Optional. Replaces surface_block in patches.
@export var patch_block: BlockType
## The lower, the more patches: 0 covers half the biome.
@export_range(0.0, 1.0) var patch_threshold: float = 0.35
## Replaces the ground under water and at its edge.
@export var shore_block: BlockType = preload("res://blocks/data/sand.tres")
## Optional. Grows along the water.
@export var bank_plant: BlockType = preload("res://blocks/data/reeds.tres")
## Water freezes over: the top block is ice.
@export var is_frozen: bool = false
@export var height_noise: FastNoiseLite = load("res://world/generation/terrain_height_noise.tres")
## Chance per 8×8 block cell, 0..1.
@export var tree_density: float
## List one twice to make it twice as common.
@export var tree_species: Array[TreeSpecies] = [preload("res://world/generation/features/trees/oak.tres")]
## Optional. What floats in the air.
@export var air_effect: AirEffect
## Colors the sky and the distance. The alpha says how much.
@export var sky_tint: Color = Color.TRANSPARENT
## Reordering the kinds changes the nodes of existing worlds.
@export var weight_by_node_kind: Dictionary[StringName, int] = {}
## Plants on top of surface_block, where the generator leaves air: chance of each per block, 0..1.
@export var ground_plants: Dictionary[BlockType, float] = {}

## One 18-block column (padding included) per local surface height, from -PAD_SIZE to
## _get_all_stone_height(): get_column() copies them instead of building every column.
var column_templates: Array[PackedByteArray]

func build_column_templates() -> void:
	column_templates = _build_column_templates_with(surface_block.id, below_block.id)

func _build_column_templates_with(surface_id: int, below_id: int) -> Array[PackedByteArray]:
	var templates: Array[PackedByteArray] = []
	for surface_height: int in range(-ChunkData.PAD_SIZE, _get_all_stone_height() + 1):
		var surface_bottom: int = maxi(surface_height - 1, -ChunkData.PAD_SIZE)
		var below_bottom: int = maxi(surface_bottom - below_block_layers, -ChunkData.PAD_SIZE)
		var column: PackedByteArray = PackedByteArray()
		column.resize(ChunkData.DATA_SIZE)
		for y: int in range(-ChunkData.PAD_SIZE, ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE):
			var block_id: int = BlockRegistry.AIR_ID
			if y < below_bottom:
				block_id = BlockRegistry.STONE_ID
			elif y < surface_bottom:
				block_id = below_id
			elif y < surface_height:
				block_id = surface_id
			column[y + ChunkData.PAD_SIZE] = block_id
		templates.append(column)
	return templates

## at_landform: the column's landform value, which tells how deep inside this biome it is.
func get_height(raw_height_noise: float, at_landform: float) -> float:
	var height: float = height_curve.sample(raw_height_noise)
	if rise_curve == null:
		return height
	var core: float = clampf(1.0 - absf(at_landform - landform) * 2.0, 0.0, 1.0)
	return lerpf(edge_height, height, rise_curve.sample(core))

## Everything below this y is stone.
func get_lowest_non_stone(surface_height: int) -> int:
	return surface_height - 1 - below_block_layers

func allows_tree_at(_surface_height: int) -> bool:
	return true

## The column's 18 blocks inside the chunk starting at chunk_start_y, padding included. Shared:
## copy it before changing it.
func get_column(surface_height: int, chunk_start_y: int, block_x: int, block_z: int) -> PackedByteArray:
	var local_surface: int = clampi(surface_height - chunk_start_y, -ChunkData.PAD_SIZE, _get_all_stone_height())
	return _get_column_templates(surface_height, block_x, block_z)[local_surface + ChunkData.PAD_SIZE]

func _get_column_templates(_surface_height: int, _block_x: int, _block_z: int) -> Array[PackedByteArray]:
	return column_templates

## The lowest local surface height at which the whole column is stone.
func _get_all_stone_height() -> int:
	return ChunkData.CHUNK_SIZE + ChunkData.PAD_SIZE + below_block_layers + 1
