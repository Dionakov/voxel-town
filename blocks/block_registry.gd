@tool
class_name BlockRegistry extends Object

static var base_dir: String = "res://blocks"

static var block_types: Array[BlockType]

static func _static_init() -> void:
	var unsorted_block_types = Array(ResourceLoader.list_directory(base_dir)) \
		.filter(func(file: String): return file.ends_with(".tres")) \
		.map(func(file: String): return ResourceLoader.load(base_dir + "/" + file, "BlockType"))

	block_types = []
	block_types.resize(unsorted_block_types.size())
	for type in unsorted_block_types:
		assert(block_types.get(type.id) == null, "Cannot register block type %s because id %s is already taken" % [type.name, type.id])
		block_types.set(type.id, type)

static func get_type(id: int) -> BlockType:
	return block_types[id]
