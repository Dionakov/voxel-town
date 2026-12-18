@tool
class_name ItemRegistry extends Object

static var base_dir: String = "res://items/data"

static var items: Dictionary[StringName, ItemDefinition]

static func _static_init() -> void:
	var items_array: Array = Array(ResourceLoader.list_directory(base_dir)) \
		.filter(func(file: String) -> bool: return file.ends_with(".tres")) \
		.map(func(file: String) -> Resource: return ResourceLoader.load(base_dir + "/" + file)) \
		.filter(func(resource: Resource) -> bool: return resource is ItemDefinition)

	items = {}
	for item: ItemDefinition in items_array:
		assert(items.get(item.id) == null, "Cannot register item %s because id %s is already taken" % [item.display_name, item.id])
		items.set(item.id, item)
		if item.block:
			item.mesh = BlockMesher.mesh_block(item.block)
		else:
			item.mesh = SpriteMesher.mesh_texture(item.icon)


	for block: BlockType in BlockRegistry.block_types:
		for drop: Drop in block.drops:
			_assert_drop_is_valid(block, drop)

static func _assert_drop_is_valid(block: BlockType, drop: Drop) -> void:
	assert(drop != null, "Block %s has an empty drop" % block.name)
	var item: ItemDefinition = items.get(drop.item_id)
	assert(item != null, "Block %s drops item '%s', which doesn't exist" % [block.name, drop.item_id])
	assert(0 <= drop.min_count and drop.min_count <= drop.max_count and drop.max_count <= item.max_stack,
			"Block %s drops %d..%d %s, needs 0 <= min <= max <= max_stack (%d)" % [block.name, drop.min_count, drop.max_count, drop.item_id, item.max_stack])

static func get_item(id: StringName) -> ItemDefinition:
	return items.get(id)
