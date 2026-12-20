@tool
class_name MountainBiome extends SnowyTop
## Grass on the slopes, bare stone above rock_height_threshold, snow on the tops.

@export var rock_height_threshold: int = 96

var _rock_column_templates: Array[PackedByteArray]

func build_column_templates() -> void:
	super.build_column_templates()
	_rock_column_templates = _build_column_templates_with(BlockRegistry.STONE_ID, BlockRegistry.STONE_ID)

func allows_tree_at(surface_height: int) -> bool:
	return surface_height < rock_height_threshold - 4

func _get_column_templates(surface_height: int, block_x: int, block_z: int) -> Array[PackedByteArray]:
	var wobbled_threshold: float = roundf(rock_height_threshold + sin((block_x - block_z) / 70.0) * 4)
	return _rock_column_templates if surface_height >= wobbled_threshold else column_templates
