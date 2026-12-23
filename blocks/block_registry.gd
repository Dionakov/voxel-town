@tool
class_name BlockRegistry extends Object

const TILES: CompressedTexture2DArray = preload("res://blocks/textures/spritesheet_tiles.png")

## Blocks the code names directly get these ids; the others follow in file name order.
const AIR_ID: int = 0
const STONE_ID: int = 1
const DIRT_ID: int = 2
const GRASS_ID: int = 3
const LOG_ID: int = 4
const LEAVES_ID: int = 5
const NODE_FILLER_ID: int = 6
const WATER_ID: int = 7
const ICE_ID: int = 8
const _FIXED_IDS: Dictionary[StringName, int] = {
	&"air": AIR_ID,
	&"stone": STONE_ID,
	&"dirt": DIRT_ID,
	&"grass": GRASS_ID,
	&"log": LOG_ID,
	&"leaves": LEAVES_ID,
	&"node_filler": NODE_FILLER_ID,
	&"water": WATER_ID,
	&"ice": ICE_ID,
}
## Chunks store ids in bytes.
const MAX_BLOCK_TYPES: int = 256

static var base_dir: String = "res://blocks/data"

## Indexed by id.
static var block_types: Array[BlockType]
static var _types_by_key: Dictionary[StringName, BlockType]
## Properties per block id (1 or 0), so hot loops (mesher, enclosed check) skip the resource lookup.
static var _opaque_by_id: PackedByteArray
static var _chunk_meshed_by_id: PackedByteArray
static var _node_part_by_id: PackedByteArray
static var _shape_by_id: PackedByteArray
static var _plant_layers_by_id: Array[PackedInt32Array]
## Texture layer per block id and face (block_id * FACE_COUNT + face), same reason.
static var _face_layers: PackedInt32Array

const FACE_COUNT: int = 6
## Added to the texture layers of glowing blocks. Same number in chunk.gdshader.
const GLOW_FLAG: int = 1024

static func _static_init() -> void:
	var files: Array = Array(ResourceLoader.list_directory(base_dir)) \
		.filter(func(file: String) -> bool: return file.ends_with(".tres"))
	files.sort()
	assert(files.size() <= MAX_BLOCK_TYPES, "%d block types, chunks store at most %d" % [files.size(), MAX_BLOCK_TYPES])

	block_types = []
	block_types.resize(files.size())
	_types_by_key = {}
	var next_id: int = _FIXED_IDS.size()
	for file: String in files:
		var type: BlockType = ResourceLoader.load(base_dir.path_join(file), "BlockType")
		type.key = StringName(file.get_basename())
		if _FIXED_IDS.has(type.key):
			type.id = _FIXED_IDS[type.key]
		else:
			type.id = next_id
			next_id += 1
		block_types[type.id] = type
		_types_by_key[type.key] = type
	for key: StringName in _FIXED_IDS:
		assert(_types_by_key.has(key), "Missing block file %s/%s.tres" % [base_dir, key])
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
		_node_part_by_id[type.id] = 1 if type.resource_node or type.id == NODE_FILLER_ID else 0
		_shape_by_id[type.id] = type.shape
		var plant_layers: PackedInt32Array = PackedInt32Array(type.plant_texture_layers)
		if plant_layers.is_empty():
			plant_layers.append(type.face_texture_layers[BlockType.Face.TOP])
		_plant_layers_by_id[type.id] = plant_layers
		for face: BlockType.Face in type.face_texture_layers:
			_face_layers[type.id * FACE_COUNT + face] = type.face_texture_layers[face] + (GLOW_FLAG if type.glows else 0)

static func _enrich_blocks() -> void:
	var start_time: int = Time.get_ticks_usec()
	for block: BlockType in block_types:
		block.particle_color = _compute_avg_color(block)
	var duration: int = Time.get_ticks_usec() - start_time
	print("Enriched blocks in %.2fms" % (duration / 1000.0))

static func _compute_avg_color(block: BlockType) -> Color:
	var size: Vector2i = Vector2i(TILES.get_width(), TILES.get_height())
	var avg_color: Color = Color.BLACK
	for face: int in BlockType.Face.size():
		var image: Image = TILES.get_layer_data(block.face_texture_layers[face])
		# Headless runs have no texture data.
		if image == null:
			return block.particle_color
		for x in size.x:
			for y in size.y:
				avg_color += image.get_pixel(x, y)
	avg_color /= size.x * size.y * BlockType.Face.size()
	return avg_color

static func get_type(id: int) -> BlockType:
	return block_types[id]

## key: the file name without extension, e.g. &"node_copper_pure". Null if there's no such block.
static func get_by_key(key: StringName) -> BlockType:
	return _types_by_key.get(key)

## The anchor block of a resource node. Null if there's no such node.
static func get_node_block(kind: StringName, purity: ResourceNodeType.Purity) -> BlockType:
	for type: BlockType in block_types:
		if type.resource_node and type.resource_node.kind == kind and type.resource_node.purity == purity:
			return type
	return null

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
