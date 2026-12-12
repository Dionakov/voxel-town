@tool
class_name BlockRegistry extends Object

static var base_dir: String = "res://blocks"

static var block_types: Array[BlockType]
## is_opaque per block id (1 or 0), so hot loops (mesher, enclosed check) skip the resource lookup.
static var _opaque_by_id: PackedByteArray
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

	_opaque_by_id = PackedByteArray()
	_opaque_by_id.resize(block_types.size())
	_face_layers = PackedInt32Array()
	_face_layers.resize(block_types.size() * FACE_COUNT)
	for type: BlockType in block_types:
		_opaque_by_id[type.id] = 1 if type.is_opaque else 0
		for face: BlockType.Face in type.face_texture_layers:
			_face_layers[type.id * FACE_COUNT + face] = type.face_texture_layers[face]

static func _assert_chunk_data_ids() -> void:
	var expected_files: Dictionary[int, String] = {
		ChunkData.AIR_ID: "air.tres",
		ChunkData.STONE_ID: "stone.tres",
		ChunkData.DIRT_ID: "dirt.tres",
		ChunkData.GRASS_ID: "grass.tres",
		ChunkData.LOG_ID: "log.tres",
		ChunkData.LEAVES_ID: "leaves.tres",
	}
	for id: int in expected_files:
		var type: BlockType = block_types[id] if id < block_types.size() else null
		assert(type != null and type.resource_path.get_file() == expected_files[id], "ChunkData id %d should be %s" % [id, expected_files[id]])

static func get_type(id: int) -> BlockType:
	return block_types[id]

static func is_opaque(id: int) -> bool:
	return get_opaque_table()[id] == 1

## Hot loops (mesher): index it with the block id. 1 = opaque. Packed arrays are copy-on-write,
## so returning it costs nothing.
static func get_opaque_table() -> PackedByteArray:
	if not _opaque_by_id:
		_static_init()
	return _opaque_by_id

## Hot loops (mesher): index it with block_id * FACE_COUNT + face.
static func get_face_layer_table() -> PackedInt32Array:
	if not _face_layers:
		_static_init()
	return _face_layers
