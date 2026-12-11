class_name ItemStack extends RefCounted

var item: ItemDefinition
var count: int = 0:
	set(value):
		assert(value > 0)
		assert(value <= item.max_stack)
		count = value

@warning_ignore("shadowed_variable")
func _init(item: ItemDefinition, count: int) -> void:
	assert(item != null)
	self.item = item
	self.count = count

func placeable_block() -> BlockType:
	return item.block

func duplicate() -> ItemStack:
	return ItemStack.new(item, count)
