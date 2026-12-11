@tool
extends EditorScript

func _run() -> void:
	for item: ItemDefinition in ItemRegistry.items.values():
		print("Item id: ", item.id, ", Item block: ", item.block.name)
