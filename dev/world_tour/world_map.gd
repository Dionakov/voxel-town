extends SceneTree
## Draws a world seen from above, without a window. Started by world_tour.sh map.
## Arguments: seed, blocks per side, output .png, blocks per pixel (default 2).

const TILES_PATH: String = "res://blocks/textures/spritesheet_tiles.png"
const TILES_PER_ROW: int = 9
const SHADE_PER_BLOCK_OF_SLOPE: float = 0.12
const LEAVES_TINT: float = 0.7
const MARKER_RADIUS_PIXELS: int = 4

var _water_color: Color
var _ice_color: Color
var _color_by_biome_id: Dictionary[int, Color] = {}


func _initialize() -> void:
	var arguments: PackedStringArray = OS.get_cmdline_user_args()
	var blocks_per_side: int = int(arguments[1])
	var blocks_per_pixel: int = int(arguments[3]) if arguments.size() > 3 else 2
	var generator: TerrainGenerator = TerrainGenerator.new(int(arguments[0]))
	_read_biome_colors()

	@warning_ignore("integer_division")
	var pixels_per_side: int = blocks_per_side / blocks_per_pixel
	var image: Image = Image.create_empty(pixels_per_side, pixels_per_side, false, Image.FORMAT_RGB8)
	var column_count_by_biome: Dictionary[String, int] = {}
	for pixel_y: int in pixels_per_side:
		var height_to_the_west: int = -1
		for pixel_x: int in pixels_per_side:
			@warning_ignore("integer_division")
			var column: Vector2i = Vector2i(pixel_x, pixel_y) * blocks_per_pixel - Vector2i.ONE * (blocks_per_side / 2)
			var height: int = generator.get_surface_height(column.x, column.y)
			var biome: BiomeDefinition = generator.get_biome(column.x, column.y)
			column_count_by_biome[biome.name] = column_count_by_biome.get(biome.name, 0) + 1
			var slope: int = 0 if height_to_the_west < 0 else height - height_to_the_west
			height_to_the_west = height
			var light: float = clampf(1.0 + slope * SHADE_PER_BLOCK_OF_SLOPE, 0.5, 1.4)
			var color: Color = _color_by_biome_id[biome.id] * light * remap(height, 60.0, 128.0, 0.85, 1.25)
			if height < RiverCarver.WATER_LEVEL:
				color = _ice_color if biome.is_frozen else _water_color
			image.set_pixel(pixel_x, pixel_y, color)

	@warning_ignore("integer_division")
	var center: Vector2i = Vector2i.ONE * (pixels_per_side / 2)
	image.fill_rect(Rect2i(center - Vector2i.ONE * MARKER_RADIUS_PIXELS, Vector2i.ONE * MARKER_RADIUS_PIXELS * 2), Color.RED)
	image.save_png(arguments[2])

	for biome_name: String in column_count_by_biome:
		print("%5.1f%% %s" % [100.0 * column_count_by_biome[biome_name] / (pixels_per_side * pixels_per_side), biome_name])
	quit()


## The surface, tinted by the leaves of wooded biomes.
func _read_biome_colors() -> void:
	# From the .png: a headless run has no texture data.
	var sheet: Image = Image.load_from_file(ProjectSettings.globalize_path(TILES_PATH))
	_water_color = _get_tile_color(sheet, BlockRegistry.get_type(BlockRegistry.WATER_ID)).darkened(0.35)
	_ice_color = _get_tile_color(sheet, BlockRegistry.get_type(BlockRegistry.ICE_ID))
	for biome: BiomeDefinition in BiomeRegistry.biomes:
		var color: Color = _get_tile_color(sheet, biome.surface_block)
		var leaves: BlockType = biome.tree_species[0].leaves_block
		if leaves:
			color = color.lerp(_get_tile_color(sheet, leaves), biome.tree_density * LEAVES_TINT)
		_color_by_biome_id[biome.id] = color


func _get_tile_color(sheet: Image, block: BlockType) -> Color:
	@warning_ignore("integer_division")
	var tile_size: int = sheet.get_width() / TILES_PER_ROW
	var layer: int = block.face_texture_layers[BlockType.Face.TOP]
	@warning_ignore("integer_division")
	var tile: Image = sheet.get_region(Rect2i(Vector2i(layer % TILES_PER_ROW, layer / TILES_PER_ROW) * tile_size, Vector2i.ONE * tile_size))
	var sum: Color = Color.BLACK
	var opaque_count: int = 0
	for y: int in range(0, tile_size, 4):
		for x: int in range(0, tile_size, 4):
			var pixel: Color = tile.get_pixel(x, y)
			if pixel.a > 0.5:
				sum += pixel
				opaque_count += 1
	return Color(sum.r / opaque_count, sum.g / opaque_count, sum.b / opaque_count)
