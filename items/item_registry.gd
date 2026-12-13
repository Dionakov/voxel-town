@tool
class_name ItemRegistry extends Object

static var base_dir: String = "res://items"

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

	for block: BlockType in BlockRegistry.block_types:
		assert(block.dropped_item_id.is_empty() or items.has(StringName(block.dropped_item_id)),
				"Block %s drops item '%s', which doesn't exist" % [block.name, block.dropped_item_id])

static func get_item(id: StringName) -> ItemDefinition:
	return items.get(id)
