@tool
class_name VolcanicBiome extends BiomeDefinition
## Dark rock split by long cracks of magma.

@export var magma_block: BlockType
## The larger, the wider the cracks: they follow the zero line of a noise.
@export_range(0.0, 0.3) var crack_width: float = 0.05
@export var crack_noise: FastNoiseLite

var _magma_column_templates: Array[PackedByteArray]

func build_column_templates() -> void:
	super.build_column_templates()
	_magma_column_templates = _build_column_templates_with(magma_block.id, magma_block.id)

func _get_column_templates(_surface_height: int, block_x: int, block_z: int) -> Array[PackedByteArray]:
	return _magma_column_templates if absf(crack_noise.get_noise_2d(block_x, block_z)) < crack_width else column_templates
