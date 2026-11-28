@tool
class_name BlockRegistry extends Object

static var base_dir: String = "res://blocks"

static var block_types: Array[BlockType]
## is_opaque per block id (1 or 0), so hot loops (mesher, enclosed check) skip the resource lookup.
static var _opaque_by_id: PackedByteArray

static func _static_init() -> void:
	var unsorted_block_types = Array(ResourceLoader.list_directory(base_dir)) \
		.filter(func(file: String): return file.ends_with(".tres")) \
		.map(func(file: String): return ResourceLoader.load(base_dir + "/" + file, "BlockType"))

	block_types = []
	block_types.resize(unsorted_block_types.size())
	for type in unsorted_block_types:
		assert(block_types.get(type.id) == null, "Cannot register block type %s because id %s is already taken" % [type.name, type.id])
		block_types.set(type.id, type)

	_opaque_by_id = PackedByteArray()
	_opaque_by_id.resize(block_types.size())
	for type: BlockType in block_types:
		_opaque_by_id[type.id] = 1 if type.is_opaque else 0

static func get_type(id: int) -> BlockType:
	return block_types[id]

static func is_opaque(id: int) -> bool:
	if not _opaque_by_id:
		_static_init()
	return _opaque_by_id[id] == 1
