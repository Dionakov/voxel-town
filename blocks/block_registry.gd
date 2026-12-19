@tool
class_name BlockRegistry extends Object

const TILES: CompressedTexture2DArray = preload("res://blocks/textures/spritesheet_tiles.png")

static var base_dir: String = "res://blocks/data"

static var block_types: Array[BlockType]
## Properties per block id (1 or 0), so hot loops (mesher, enclosed check) skip the resource lookup.
static var _opaque_by_id: PackedByteArray
static var _chunk_meshed_by_id: PackedByteArray
static var _node_part_by_id: PackedByteArray
static var _shape_by_id: PackedByteArray
static var _plant_layers_by_id: Array[PackedInt32Array]
## Texture layer per block id and face (block_id * FACE_COUNT + face), same reason.
static var _face_layers: PackedInt32Array

const FACE_COUNT: int = 6

static func _static_init() -> void:
	var unsorted_block_types = Array(ResourceLoader.list_directory(base_dir)) \
		.filter(func(file: String): return file.ends_with(".tres")) \
		.map(func(file: String): return ResourceLoader.load(base_dir + "/" + file, "BlockType"))

	block_types = []
	block_types.resize(unsorted_block_types.size())
	for type in unsorted_block_types:
		assert(block_types.get(type.id) == null, "Cannot register block type %s because id %s is already taken" % [type.name, type.id])
		block_types.set(type.id, type)
	_assert_chunk_data_ids()
	_enrich_blocks()

	_opaque_by_id = PackedByteArray()
	_opaque_by_id.resize(block_types.size())
	_chunk_meshed_by_id = PackedByteArray()
	_chunk_meshed_by_id.resize(block_types.size())
	_node_part_by_id = PackedByteArray()
	_node_part_by_id.resize(block_types.size())
	_shape_by_id = PackedByteArray()
	_shape_by_id.resize(block_types.size())
	_plant_layers_by_id = []
	_plant_layers_by_id.resize(block_types.size())
	_face_layers = PackedInt32Array()
	_face_layers.resize(block_types.size() * FACE_COUNT)
	for type: BlockType in block_types:
		_opaque_by_id[type.id] = 1 if type.is_opaque else 0
		_chunk_meshed_by_id[type.id] = 1 if type.is_chunk_meshed else 0
		_node_part_by_id[type.id] = 1 if type.resource_node or type.id == ChunkData.NODE_FILLER_ID else 0
		_shape_by_id[type.id] = type.shape
		var plant_layers: PackedInt32Array = PackedInt32Array(type.plant_texture_layers)
		if plant_layers.is_empty():
			plant_layers.append(type.face_texture_layers[BlockType.Face.TOP])
		_plant_layers_by_id[type.id] = plant_layers
		for face: BlockType.Face in type.face_texture_layers:
			_face_layers[type.id * FACE_COUNT + face] = type.face_texture_layers[face]

static func _enrich_blocks() -> void:
	var start_time: int = Time.get_ticks_usec()
	for block in block_types:
		block.particle_color = _compute_avg_color(block)
		if block.resource_node:
			block.hardness = block.resource_node.hardness()
	var duration: int = Time.get_ticks_usec() - start_time
	print("Enriched blocks in %.2fms" % (duration / 1000.0))

static func _compute_avg_color(block: BlockType) -> Color:
	var size: Vector2i = Vector2i(TILES.get_width(), TILES.get_height())
	var avg_color: Color = Color.BLACK
	for face: int in BlockType.Face.size():
		var image: Image = TILES.get_layer_data(block.face_texture_layers[face])
		for x in size.x:
			for y in size.y:
				avg_color += image.get_pixel(x, y)
	avg_color /= size.x * size.y * BlockType.Face.size()
	return avg_color

static func _assert_chunk_data_ids() -> void:
	var expected_files: Dictionary[int, String] = {
		ChunkData.AIR_ID: "air.tres",
		ChunkData.STONE_ID: "stone.tres",
		ChunkData.DIRT_ID: "dirt.tres",
		ChunkData.GRASS_ID: "grass.tres",
		ChunkData.LOG_ID: "log.tres",
		ChunkData.LEAVES_ID: "leaves.tres",
		ChunkData.NODE_FILLER_ID: "node_filler.tres",
	}
	for id: int in expected_files:
		var type: BlockType = block_types[id] if id < block_types.size() else null
		assert(type != null and type.resource_path.get_file() == expected_files[id], "ChunkData id %d should be %s" % [id, expected_files[id]])

static func get_type(id: int) -> BlockType:
	return block_types[id]

static func is_opaque(id: int) -> bool:
	return get_opaque_table()[id] == 1

static func is_node_part(id: int) -> bool:
	return get_node_part_table()[id] == 1

## Hot loops (mesher): index it with the block id. 1 = opaque. Packed arrays are copy-on-write,
## so returning it costs nothing.
static func get_opaque_table() -> PackedByteArray:
	if not _opaque_by_id:
		_static_init()
	return _opaque_by_id

static func get_chunk_meshed_table() -> PackedByteArray:
	if not _chunk_meshed_by_id:
		_static_init()
	return _chunk_meshed_by_id

static func get_node_part_table() -> PackedByteArray:
	if not _node_part_by_id:
		_static_init()
	return _node_part_by_id

static func is_plant(id: int) -> bool:
	return get_shape_table()[id] == BlockType.Shape.CROSS

## Hot loops (mesher): index it with the block id, values are BlockType.Shape.
static func get_shape_table() -> PackedByteArray:
	if not _shape_by_id:
		_static_init()
	return _shape_by_id

## The texture layers a CROSS block picks from. Never empty.
static func get_plant_layers(id: int) -> PackedInt32Array:
	if not _plant_layers_by_id:
		_static_init()
	return _plant_layers_by_id[id]

## Hot loops (mesher): index it with block_id * FACE_COUNT + face.
static func get_face_layer_table() -> PackedInt32Array:
	if not _face_layers:
		_static_init()
	return _face_layers
