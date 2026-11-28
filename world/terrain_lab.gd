@tool
extends Node2D

@export_tool_button("Regenerate", "Blend") var regenerate: Callable = _regenerate
@export_tool_button("Random seed", "RandomNumberGenerator") var random_seed: Callable = _random_seed
@export var terrain_seed: int = 0
@export var biome_colors: Dictionary[BiomeDefinition, Color] = {}


func _regenerate() -> void:
	var size: Vector2i = $TextureRect.size.floor()
	
	var terrain_generator = TerrainGenerator.new(terrain_seed)
	var terrain_image: Image = Image.create_empty($TextureRect.size.x, $TextureRect.size.y, false, Image.FORMAT_RGBA8)

	for x in size.x:
		for y in size.y:
			var height: int = terrain_generator.get_surface_height(x, y)
			var color: Color = biome_colors.get(terrain_generator.get_biome(x, y))
			var height_ratio = (float(height) - TerrainGenerator.MIN_HEIGHT) / (TerrainGenerator.MAX_HEIGHT - TerrainGenerator.MIN_HEIGHT)
			color.a = height_ratio
			terrain_image.set_pixel(x, y, color)

	var image_texture: ImageTexture = ImageTexture.create_from_image(terrain_image)
	$TextureRect.texture = image_texture

func _random_seed() -> void:
	terrain_seed = randi()
	_regenerate()
