@tool
extends Node2D

@export_tool_button("Regenerate", "Blend") var regenerate: Callable = _regenerate
@export_tool_button("Random seed", "RandomNumberGenerator") var random_seed: Callable = _random_seed
@export var terrain_seed: int = 0
@export var color: Color = Color.WHITE

func _regenerate() -> void:
	var size: Vector2i = $TextureRect.size.floor()
	
	var terrain_generator = TerrainGenerator.new(terrain_seed)
	var terrain_image: Image = Image.create_empty($TextureRect.size.x, $TextureRect.size.y, false, Image.FORMAT_RGBA8)
	var min_alpha: float = 10.0
	var min_noise: float = 10.0
	var max_alpha: float = -10.0
	var max_noise: float = -10.0

	for x in size.x:
		for y in size.y:
			var height: int = terrain_generator.get_surface_height(x, y)
			var noise: float = terrain_generator._noise.get_noise_2d(x, y)
			color.a = 1.0 - (float(height) - TerrainGenerator.MIN_HEIGHT) / (TerrainGenerator.MAX_HEIGHT - TerrainGenerator.MIN_HEIGHT)
			terrain_image.set_pixel(x, y, color)

			min_noise = minf(min_noise, noise)
			max_noise = maxf(max_noise, noise)
			
			min_alpha = minf(min_alpha, color.a)
			max_alpha = maxf(max_alpha, color.a)
	
	var image_texture: ImageTexture = ImageTexture.create_from_image(terrain_image)
	$TextureRect.texture = image_texture
	print("min_alpha: %.2f, max_alpha: %.2f" % [min_alpha, max_alpha])
	print("min_noise: %.2f, max_noise: %.2f" % [min_noise, max_noise])

func _random_seed() -> void:
	terrain_seed = randi()
	_regenerate()
