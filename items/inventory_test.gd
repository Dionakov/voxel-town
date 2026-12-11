@tool
extends EditorScript

const LEFT = MOUSE_BUTTON_LEFT
const RIGHT = MOUSE_BUTTON_RIGHT
const EMPTY = "empty"

static var _failures: int = 0


func _run() -> void:
	var failures: int = run_all()
	print("Inventory tests: %s" % ("all passed" if failures == 0 else "%d failed" % failures))


static func run_all() -> int:
	_failures = 0
	var tests: Array[Callable] = [
		_test_slots_start_empty,
		_test_add_fills_first_empty_slots,
		_test_add_tops_up_existing_stacks_first,
		_test_add_returns_leftover_when_full,
		_test_get_slot_returns_a_copy,
		_test_remove_from_slot_reduces_count,
		_test_remove_from_slot_empties_slot_at_zero,
		_test_count_of,
		_test_click_slot_emits_signals,
		_test_add_emits_items_added_per_slot,
		_test_get_held_returns_a_copy,
		_test_return_held_with_nothing_held,
		_test_return_held_to_empty_inventory,
		_test_return_held_tops_up_existing_stacks_first,
		_test_return_held_keeps_leftover_when_full,
		_test_export_import_round_trip_through_json,
		_test_import_puts_held_back_in_slots,
		_test_import_unknown_item_loads_as_empty,
		_test_import_splits_count_above_max_stack,
		_test_import_ignores_broken_entries,
		_test_import_old_save_gives_empty_inventory,
		_test_import_clamps_selected_slot,
		_test_revision_changes_on_every_change,
	]
	for test: Callable in tests:
		_run_test(test.get_method(), test)
	for test_case: Dictionary in _click_slot_cases():
		_run_test("click_slot: " + test_case["name"], _test_click_slot.bind(test_case))
	return _failures


static func _test_slots_start_empty() -> bool:
	var inventory: Inventory = Inventory.new()
	var occupied: int = range(Inventory.SLOTS_COUNT).filter(
		func(index: int) -> bool: return inventory.get_slot(index) != null).size()
	_check("slots start empty", 0, occupied)
	return true


static func _test_add_fills_first_empty_slots() -> bool:
	var inventory: Inventory = Inventory.new()
	_check("add stone leftover", 0, inventory.add(_item("stone"), 50))
	_check("add dirt leftover", 0, inventory.add(_item("dirt"), 55))
	_check("stone goes to slot 0", "stone x50", _describe(inventory.get_slot(0)))
	_check("dirt goes to slot 1", "dirt x55", _describe(inventory.get_slot(1)))
	return true


static func _test_add_tops_up_existing_stacks_first() -> bool:
	var inventory: Inventory = _inventory_with(["stone x50", "dirt x55"])
	_check("add stone leftover", 0, inventory.add(_item("stone"), 100))
	_check("existing stack is topped up", "stone x100", _describe(inventory.get_slot(0)))
	_check("other stack is untouched", "dirt x55", _describe(inventory.get_slot(1)))
	_check("rest goes to next empty slot", "stone x50", _describe(inventory.get_slot(2)))
	return true


static func _test_add_returns_leftover_when_full() -> bool:
	var inventory: Inventory = Inventory.new()
	for i: int in Inventory.SLOTS_COUNT - 1:
		inventory.add(_item("stone"), 100)
	_check("last slot takes what fits", 0, inventory.add(_item("stone"), 50))
	_check("leftover when full", 50, inventory.add(_item("stone"), 100))
	return true


static func _test_get_slot_returns_a_copy() -> bool:
	var inventory: Inventory = _inventory_with(["stone x50"])
	var copy: ItemStack = inventory.get_slot(0)
	inventory.add(_item("stone"), 30)
	_check("copy is unchanged", "stone x50", _describe(copy))
	_check("slot is changed", "stone x80", _describe(inventory.get_slot(0)))
	return true


static func _test_remove_from_slot_reduces_count() -> bool:
	var inventory: Inventory = _inventory_with(["stone x50"])
	inventory.remove_from_slot(0, 20)
	_check("remove reduces count", "stone x30", _describe(inventory.get_slot(0)))
	return true


static func _test_remove_from_slot_empties_slot_at_zero() -> bool:
	var inventory: Inventory = _inventory_with(["stone x50"])
	inventory.remove_from_slot(0, 50)
	_check("remove all empties slot", EMPTY, _describe(inventory.get_slot(0)))
	return true


static func _test_count_of() -> bool:
	var inventory: Inventory = Inventory.new()
	_check("no stone at first", 0, inventory.count_of(_item("stone")))
	inventory.add(_item("stone"), 150)
	inventory.add(_item("dirt"), 55)
	_check("stone across stacks", 150, inventory.count_of(_item("stone")))
	_check("dirt", 55, inventory.count_of(_item("dirt")))
	return true


static func _test_click_slot_emits_signals() -> bool:
	var inventory: Inventory = _inventory_with(["stone x50"])
	var changed_slots: Array[int] = []
	var held_changes: Array[int] = [0]
	inventory.slot_changed.connect(func(index: int) -> void: changed_slots.append(index))
	inventory.held_changed.connect(func() -> void: held_changes[0] += 1)
	inventory.click_slot(0, LEFT)
	_check("slot_changed emitted for the clicked slot", [0], changed_slots)
	_check("held_changed emitted", true, held_changes[0] > 0)
	return true


static func _test_add_emits_items_added_per_slot() -> bool:
	var inventory: Inventory = _inventory_with(["stone x90"])
	var added: Array[String] = []
	inventory.items_added.connect(func(index: int, count: int) -> void: added.append("%d+%d" % [index, count]))
	inventory.add(_item("stone"), 30)
	_check("items_added: top-up then new stack", ["0+10", "1+20"], added)
	return true


static func _test_get_held_returns_a_copy() -> bool:
	var inventory: Inventory = _inventory_with(["stone x50"])
	inventory.click_slot(0, LEFT)
	var copy: ItemStack = inventory.get_held()
	copy.count = 1
	_check("get_held: changing the copy changes nothing", "stone x50", _describe(inventory.get_held()))
	return true


static func _test_return_held_with_nothing_held() -> bool:
	var inventory: Inventory = _inventory_with(["stone x50"])
	_check("return_held with nothing held: leftover", 0, inventory.return_held())
	_check("return_held with nothing held: held", EMPTY, _describe(inventory.get_held()))
	_check("return_held with nothing held: slot", "stone x50", _describe(inventory.get_slot(0)))
	return true


static func _test_return_held_to_empty_inventory() -> bool:
	var inventory: Inventory = Inventory.new()
	inventory._set_held(_parse("stone x30"))
	_check("return_held to empty inventory: leftover", 0, inventory.return_held())
	_check("return_held to empty inventory: held", EMPTY, _describe(inventory.get_held()))
	_check("return_held to empty inventory: slot", "stone x30", _describe(inventory.get_slot(0)))
	return true


static func _test_return_held_tops_up_existing_stacks_first() -> bool:
	var inventory: Inventory = _inventory_with(["dirt x10", "stone x90"])
	inventory._set_held(_parse("stone x30"))
	inventory.return_held()
	_check("return_held tops up: held", EMPTY, _describe(inventory.get_held()))
	_check("return_held tops up: other item untouched", "dirt x10", _describe(inventory.get_slot(0)))
	_check("return_held tops up: existing stack", "stone x100", _describe(inventory.get_slot(1)))
	_check("return_held tops up: rest in next empty slot", "stone x20", _describe(inventory.get_slot(2)))
	return true


static func _test_return_held_keeps_leftover_when_full() -> bool:
	var inventory: Inventory = Inventory.new()
	for i: int in Inventory.SLOTS_COUNT - 1:
		inventory.add(_item("dirt"), 100)
	inventory.add(_item("stone"), 90)
	inventory._set_held(_parse("stone x30"))
	_check("return_held when full: leftover", 20, inventory.return_held())
	_check("return_held when full: leftover stays held", "stone x20", _describe(inventory.get_held()))
	_check("return_held when full: last slot filled", "stone x100", _describe(inventory.get_slot(Inventory.SLOTS_COUNT - 1)))
	return true


static func _test_export_import_round_trip_through_json() -> bool:
	var original: Inventory = _inventory_with(["stone x50", "dirt x55"])
	original.selected_slot = 6
	var data: Dictionary = JSON.parse_string(JSON.stringify(original.export_data()))
	var loaded: Inventory = Inventory.new()
	loaded.import_data(data)
	_check("round trip: slot 0", "stone x50", _describe(loaded.get_slot(0)))
	_check("round trip: slot 1", "dirt x55", _describe(loaded.get_slot(1)))
	_check("round trip: slot 2", EMPTY, _describe(loaded.get_slot(2)))
	_check("round trip: selected slot", 6, loaded.selected_slot)
	return true


static func _test_import_puts_held_back_in_slots() -> bool:
	var original: Inventory = _inventory_with(["stone x50"])
	original._set_held(_parse("dirt x10"))
	var loaded: Inventory = Inventory.new()
	loaded.import_data(original.export_data())
	_check("import held: slot 0", "stone x50", _describe(loaded.get_slot(0)))
	_check("import held: back in a slot", "dirt x10", _describe(loaded.get_slot(1)))
	_check("import held: nothing held", EMPTY, _describe(loaded.get_held()))
	return true


static func _test_import_unknown_item_loads_as_empty() -> bool:
	var inventory: Inventory = Inventory.new()
	inventory.import_data({"slots": [["unobtainium", 5], ["stone", 3]]})
	_check("import unknown item: empty slot", EMPTY, _describe(inventory.get_slot(0)))
	_check("import unknown item: next slot loads", "stone x3", _describe(inventory.get_slot(1)))
	return true


static func _test_import_splits_count_above_max_stack() -> bool:
	var inventory: Inventory = Inventory.new()
	inventory.import_data({"slots": [["stone", 250], null, ["dirt", 5]]})
	_check("import split: slot 0 clamped", "stone x100", _describe(inventory.get_slot(0)))
	_check("import split: rest in first empty slot", "stone x100", _describe(inventory.get_slot(1)))
	_check("import split: other slot untouched", "dirt x5", _describe(inventory.get_slot(2)))
	_check("import split: last of the rest", "stone x50", _describe(inventory.get_slot(3)))
	_check("import split: nothing lost", 250, inventory.count_of(_item("stone")))
	return true


static func _test_import_ignores_broken_entries() -> bool:
	var inventory: Inventory = Inventory.new()
	inventory.import_data({"slots": [["stone", 0], ["stone", -3], "garbage", ["stone"], [42, 5]]})
	_check("import broken entries: nothing loaded", 0, inventory.count_of(_item("stone")))
	inventory.import_data({"slots": "garbage"})
	_check("import slots not a list: empty", EMPTY, _describe(inventory.get_slot(0)))
	return true


static func _test_import_old_save_gives_empty_inventory() -> bool:
	var inventory: Inventory = _inventory_with(["stone x50"])
	inventory.selected_slot = 4
	inventory.import_data({})
	_check("import old save: slot emptied", EMPTY, _describe(inventory.get_slot(0)))
	_check("import old save: selection reset", 0, inventory.selected_slot)
	return true


static func _test_import_clamps_selected_slot() -> bool:
	var inventory: Inventory = Inventory.new()
	inventory.import_data({"selected_slot": 42})
	_check("import selected slot above hotbar", Inventory.HOTBAR_SIZE - 1, inventory.selected_slot)
	inventory.import_data({"selected_slot": "garbage"})
	_check("import selected slot not a number", 0, inventory.selected_slot)
	return true


static func _test_revision_changes_on_every_change() -> bool:
	var inventory: Inventory = Inventory.new()
	var revision: int = inventory.get_revision()
	inventory.add(_item("stone"), 10)
	_check("revision changes on add", true, inventory.get_revision() != revision)
	revision = inventory.get_revision()
	inventory.selected_slot = 3
	_check("revision changes on selection", true, inventory.get_revision() != revision)
	revision = inventory.get_revision()
	inventory.click_slot(0, LEFT)
	_check("revision changes on click", true, inventory.get_revision() != revision)
	revision = inventory.get_revision()
	inventory.export_data()
	inventory.get_slot(0)
	_check("revision unchanged by reads", revision, inventory.get_revision())
	return true


static func _click_slot_cases() -> Array[Dictionary]:
	return [
		{"name": "nothing held, empty slot, left", "held": EMPTY, "slot": EMPTY, "button": LEFT, "held_after": EMPTY, "slot_after": EMPTY},
		{"name": "nothing held, empty slot, right", "held": EMPTY, "slot": EMPTY, "button": RIGHT, "held_after": EMPTY, "slot_after": EMPTY},
		{"name": "nothing held, left picks up all", "held": EMPTY, "slot": "stone x50", "button": LEFT, "held_after": "stone x50", "slot_after": EMPTY},
		{"name": "nothing held, right picks up half", "held": EMPTY, "slot": "stone x50", "button": RIGHT, "held_after": "stone x25", "slot_after": "stone x25"},
		{"name": "nothing held, right rounds held half up", "held": EMPTY, "slot": "stone x5", "button": RIGHT, "held_after": "stone x3", "slot_after": "stone x2"},
		{"name": "nothing held, right on a single item", "held": EMPTY, "slot": "stone x1", "button": RIGHT, "held_after": "stone x1", "slot_after": EMPTY},
		{"name": "held, empty slot, left puts down all", "held": "stone x30", "slot": EMPTY, "button": LEFT, "held_after": EMPTY, "slot_after": "stone x30"},
		{"name": "held, empty slot, right puts down one", "held": "stone x30", "slot": EMPTY, "button": RIGHT, "held_after": "stone x29", "slot_after": "stone x1"},
		{"name": "held one, empty slot, right puts it down", "held": "stone x1", "slot": EMPTY, "button": RIGHT, "held_after": EMPTY, "slot_after": "stone x1"},
		{"name": "same item, left merges all", "held": "stone x30", "slot": "stone x50", "button": LEFT, "held_after": EMPTY, "slot_after": "stone x80"},
		{"name": "same item, left merges up to max_stack", "held": "stone x30", "slot": "stone x90", "button": LEFT, "held_after": "stone x20", "slot_after": "stone x100"},
		{"name": "same item, left on a full slot", "held": "stone x30", "slot": "stone x100", "button": LEFT, "held_after": "stone x30", "slot_after": "stone x100"},
		{"name": "same item, right puts down one", "held": "stone x30", "slot": "stone x50", "button": RIGHT, "held_after": "stone x29", "slot_after": "stone x51"},
		{"name": "same item, right puts down the last one", "held": "stone x1", "slot": "stone x50", "button": RIGHT, "held_after": EMPTY, "slot_after": "stone x51"},
		{"name": "same item, right on a full slot", "held": "stone x30", "slot": "stone x100", "button": RIGHT, "held_after": "stone x30", "slot_after": "stone x100"},
		{"name": "other item, left swaps", "held": "dirt x10", "slot": "stone x50", "button": LEFT, "held_after": "stone x50", "slot_after": "dirt x10"},
		{"name": "other item, right swaps", "held": "dirt x10", "slot": "stone x50", "button": RIGHT, "held_after": "stone x50", "slot_after": "dirt x10"},
	]


static func _test_click_slot(test_case: Dictionary) -> bool:
	var inventory: Inventory = _inventory_with([test_case["slot"]])
	inventory._set_held(_parse(test_case["held"]))
	inventory.click_slot(0, test_case["button"])
	_check(test_case["name"] + " (held)", test_case["held_after"], _describe(inventory.get_held()))
	_check(test_case["name"] + " (slot)", test_case["slot_after"], _describe(inventory.get_slot(0)))
	return true


static func _inventory_with(stacks: Array) -> Inventory:
	var inventory: Inventory = Inventory.new()
	for text: String in stacks:
		var stack: ItemStack = _parse(text)
		if stack:
			inventory.add(stack.item, stack.count)
	return inventory


static func _item(id: StringName) -> ItemDefinition:
	return ItemRegistry.get_item(id)


static func _parse(text: String) -> ItemStack:
	if text == EMPTY:
		return null
	var parts: PackedStringArray = text.split(" x")
	return ItemStack.new(_item(parts[0]), int(parts[1]))


static func _describe(stack: ItemStack) -> String:
	if not stack:
		return EMPTY
	return "%s x%d" % [stack.item.id, stack.count]


static func _run_test(test_name: String, test: Callable) -> void:
	if test.call() != true:
		_fail(test_name, "did not finish (script error)")


static func _check(test_name: String, expected: Variant, actual: Variant) -> void:
	if actual == expected:
		print("SUCCESS [%s]" % test_name)
	else:
		_fail(test_name, "expected %s but got %s" % [expected, actual])


static func _fail(test_name: String, reason: String) -> void:
	_failures += 1
	printerr("FAILURE [%s]: %s" % [test_name, reason])
