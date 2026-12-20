extends GdUnitTestSuite

const LEFT = MOUSE_BUTTON_LEFT
const RIGHT = MOUSE_BUTTON_RIGHT
const EMPTY = "empty"


func test_slots_start_empty() -> void:
	var inventory: Inventory = Inventory.new()
	var occupied: Array = range(Inventory.SLOTS_COUNT).filter(
		func(index: int) -> bool: return inventory.get_slot(index) != null)
	assert_array(occupied).is_empty()


func test_add_fills_first_empty_slots() -> void:
	var inventory: Inventory = Inventory.new()
	assert_int(inventory.add(_item("stone"), 50)).is_zero()
	assert_int(inventory.add(_item("dirt"), 55)).is_zero()
	assert_array(_describe_slots(inventory, 2)).contains_exactly(["stone x50", "dirt x55"])


func test_add_tops_up_existing_stacks_first() -> void:
	var inventory: Inventory = _inventory_with(["stone x50", "dirt x55"])
	assert_int(inventory.add(_item("stone"), 100)).is_zero()
	assert_array(_describe_slots(inventory, 3)).contains_exactly(["stone x100", "dirt x55", "stone x50"])


func test_add_returns_leftover_when_full() -> void:
	var inventory: Inventory = Inventory.new()
	for i: int in Inventory.SLOTS_COUNT - 1:
		inventory.add(_item("stone"), 100)
	assert_int(inventory.add(_item("stone"), 50)).append_failure_message("last slot takes what fits").is_zero()
	assert_int(inventory.add(_item("stone"), 100)).is_equal(50)


func test_get_slot_returns_a_copy() -> void:
	var inventory: Inventory = _inventory_with(["stone x50"])
	var copy: ItemStack = inventory.get_slot(0)
	inventory.add(_item("stone"), 30)
	assert_str(_describe(copy)).is_equal("stone x50")
	assert_str(_describe(inventory.get_slot(0))).is_equal("stone x80")


func test_remove_from_slot_reduces_count() -> void:
	var inventory: Inventory = _inventory_with(["stone x50"])
	inventory.remove_from_slot(0, 20)
	assert_str(_describe(inventory.get_slot(0))).is_equal("stone x30")


func test_remove_from_slot_empties_slot_at_zero() -> void:
	var inventory: Inventory = _inventory_with(["stone x50"])
	inventory.remove_from_slot(0, 50)
	assert_str(_describe(inventory.get_slot(0))).is_equal(EMPTY)


func test_count_of() -> void:
	var inventory: Inventory = Inventory.new()
	assert_int(inventory.count_of(_item("stone"))).is_zero()
	inventory.add(_item("stone"), 150)
	inventory.add(_item("dirt"), 55)
	assert_int(inventory.count_of(_item("stone"))).is_equal(150)
	assert_int(inventory.count_of(_item("dirt"))).is_equal(55)


func test_click_slot_emits_signals() -> void:
	var inventory: Inventory = _inventory_with(["stone x50"])
	var changed_slots: Array[int] = []
	var held_changes: Array[int] = [0]
	inventory.slot_changed.connect(func(index: int) -> void: changed_slots.append(index))
	inventory.held_changed.connect(func() -> void: held_changes[0] += 1)
	inventory.click_slot(0, LEFT)
	assert_array(changed_slots).contains_exactly([0])
	assert_int(held_changes[0]).is_greater(0)


func test_add_emits_items_added_per_slot() -> void:
	var inventory: Inventory = _inventory_with(["stone x90"])
	var added: Array[String] = []
	inventory.items_added.connect(func(index: int, count: int) -> void: added.append("%d+%d" % [index, count]))
	inventory.add(_item("stone"), 30)
	assert_array(added).contains_exactly(["0+10", "1+20"])


func test_get_held_returns_a_copy() -> void:
	var inventory: Inventory = _inventory_with(["stone x50"])
	inventory.click_slot(0, LEFT)
	inventory.get_held().count = 1
	assert_str(_describe(inventory.get_held())).is_equal("stone x50")


func test_return_held_with_nothing_held() -> void:
	var inventory: Inventory = _inventory_with(["stone x50"])
	assert_int(inventory.return_held()).is_zero()
	assert_str(_describe(inventory.get_held())).is_equal(EMPTY)
	assert_str(_describe(inventory.get_slot(0))).is_equal("stone x50")


func test_return_held_to_empty_inventory() -> void:
	var inventory: Inventory = Inventory.new()
	inventory._set_held(_parse("stone x30"))
	assert_int(inventory.return_held()).is_zero()
	assert_str(_describe(inventory.get_held())).is_equal(EMPTY)
	assert_str(_describe(inventory.get_slot(0))).is_equal("stone x30")


func test_return_held_tops_up_existing_stacks_first() -> void:
	var inventory: Inventory = _inventory_with(["dirt x10", "stone x90"])
	inventory._set_held(_parse("stone x30"))
	inventory.return_held()
	assert_str(_describe(inventory.get_held())).is_equal(EMPTY)
	assert_array(_describe_slots(inventory, 3)).contains_exactly(["dirt x10", "stone x100", "stone x20"])


func test_return_held_keeps_leftover_when_full() -> void:
	var inventory: Inventory = Inventory.new()
	for i: int in Inventory.SLOTS_COUNT - 1:
		inventory.add(_item("dirt"), 100)
	inventory.add(_item("stone"), 90)
	inventory._set_held(_parse("stone x30"))
	assert_int(inventory.return_held()).is_equal(20)
	assert_str(_describe(inventory.get_held())).is_equal("stone x20")
	assert_str(_describe(inventory.get_slot(Inventory.SLOTS_COUNT - 1))).is_equal("stone x100")


func test_export_import_round_trip_through_json() -> void:
	var original: Inventory = _inventory_with(["stone x50", "dirt x55"])
	original.selected_slot = 6
	var data: Dictionary = JSON.parse_string(JSON.stringify(original.export_data()))
	var loaded: Inventory = Inventory.new()
	loaded.import_data(data)
	assert_array(_describe_slots(loaded, 3)).contains_exactly(["stone x50", "dirt x55", EMPTY])
	assert_int(loaded.selected_slot).is_equal(6)


func test_import_puts_held_back_in_slots() -> void:
	var original: Inventory = _inventory_with(["stone x50"])
	original._set_held(_parse("dirt x10"))
	var loaded: Inventory = Inventory.new()
	loaded.import_data(original.export_data())
	assert_array(_describe_slots(loaded, 2)).contains_exactly(["stone x50", "dirt x10"])
	assert_str(_describe(loaded.get_held())).is_equal(EMPTY)


func test_import_unknown_item_loads_as_empty() -> void:
	var inventory: Inventory = Inventory.new()
	inventory.import_data({"slots": [["unobtainium", 5], ["stone", 3]]})
	assert_array(_describe_slots(inventory, 2)).contains_exactly([EMPTY, "stone x3"])


func test_import_splits_count_above_max_stack() -> void:
	var inventory: Inventory = Inventory.new()
	inventory.import_data({"slots": [["stone", 250], null, ["dirt", 5]]})
	assert_array(_describe_slots(inventory, 4)).contains_exactly(["stone x100", "stone x100", "dirt x5", "stone x50"])
	assert_int(inventory.count_of(_item("stone"))).is_equal(250)


func test_import_ignores_broken_entries() -> void:
	var inventory: Inventory = Inventory.new()
	inventory.import_data({"slots": [["stone", 0], ["stone", -3], "garbage", ["stone"], [42, 5]]})
	assert_int(inventory.count_of(_item("stone"))).is_zero()
	inventory.import_data({"slots": "garbage"})
	assert_str(_describe(inventory.get_slot(0))).is_equal(EMPTY)


func test_import_old_save_gives_empty_inventory() -> void:
	var inventory: Inventory = _inventory_with(["stone x50"])
	inventory.selected_slot = 4
	inventory.import_data({})
	assert_str(_describe(inventory.get_slot(0))).is_equal(EMPTY)
	assert_int(inventory.selected_slot).is_zero()


func test_import_clamps_selected_slot() -> void:
	var inventory: Inventory = Inventory.new()
	inventory.import_data({"selected_slot": 42})
	assert_int(inventory.selected_slot).is_equal(Inventory.HOTBAR_SIZE - 1)
	inventory.import_data({"selected_slot": "garbage"})
	assert_int(inventory.selected_slot).is_zero()


func test_revision_changes_on_every_change() -> void:
	var inventory: Inventory = Inventory.new()
	var revision: int = inventory.get_revision()
	inventory.add(_item("stone"), 10)
	assert_int(inventory.get_revision()).append_failure_message("add").is_not_equal(revision)
	revision = inventory.get_revision()
	inventory.selected_slot = 3
	assert_int(inventory.get_revision()).append_failure_message("selection").is_not_equal(revision)
	revision = inventory.get_revision()
	inventory.click_slot(0, LEFT)
	assert_int(inventory.get_revision()).append_failure_message("click").is_not_equal(revision)
	revision = inventory.get_revision()
	inventory.export_data()
	inventory.get_slot(0)
	assert_int(inventory.get_revision()).append_failure_message("reads").is_equal(revision)


func test_click_slot(held: String, slot: String, button: int, held_after: String, slot_after: String, test_parameters: Array = [
	# Nothing held
	[EMPTY, EMPTY, LEFT, EMPTY, EMPTY],
	[EMPTY, EMPTY, RIGHT, EMPTY, EMPTY],
	[EMPTY, "stone x50", LEFT, "stone x50", EMPTY],
	[EMPTY, "stone x50", RIGHT, "stone x25", "stone x25"],
	[EMPTY, "stone x5", RIGHT, "stone x3", "stone x2"],
	[EMPTY, "stone x1", RIGHT, "stone x1", EMPTY],
	# Held, empty slot
	["stone x30", EMPTY, LEFT, EMPTY, "stone x30"],
	["stone x30", EMPTY, RIGHT, "stone x29", "stone x1"],
	["stone x1", EMPTY, RIGHT, EMPTY, "stone x1"],
	# Same item
	["stone x30", "stone x50", LEFT, EMPTY, "stone x80"],
	["stone x30", "stone x90", LEFT, "stone x20", "stone x100"],
	["stone x30", "stone x100", LEFT, "stone x30", "stone x100"],
	["stone x30", "stone x50", RIGHT, "stone x29", "stone x51"],
	["stone x1", "stone x50", RIGHT, EMPTY, "stone x51"],
	["stone x30", "stone x100", RIGHT, "stone x30", "stone x100"],
	# Other item swaps
	["dirt x10", "stone x50", LEFT, "stone x50", "dirt x10"],
	["dirt x10", "stone x50", RIGHT, "stone x50", "dirt x10"],
]) -> void:
	var inventory: Inventory = _inventory_with([slot])
	inventory._set_held(_parse(held))
	inventory.click_slot(0, button)
	assert_array([_describe(inventory.get_held()), _describe(inventory.get_slot(0))]) \
		.append_failure_message("[held, slot] after clicking") \
		.contains_exactly([held_after, slot_after])


func _inventory_with(stacks: Array) -> Inventory:
	var inventory: Inventory = Inventory.new()
	for text: String in stacks:
		var stack: ItemStack = _parse(text)
		if stack:
			inventory.add(stack.item, stack.count)
	return inventory


func _item(id: StringName) -> ItemDefinition:
	return ItemRegistry.get_item(id)


func _parse(text: String) -> ItemStack:
	if text == EMPTY:
		return null
	var parts: PackedStringArray = text.split(" x")
	return ItemStack.new(_item(parts[0]), int(parts[1]))


func _describe(stack: ItemStack) -> String:
	if not stack:
		return EMPTY
	return "%s x%d" % [stack.item.id, stack.count]


func _describe_slots(inventory: Inventory, count: int) -> Array[String]:
	var descriptions: Array[String] = []
	for index: int in count:
		descriptions.append(_describe(inventory.get_slot(index)))
	return descriptions
