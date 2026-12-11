class_name Inventory extends RefCounted

const SLOTS_COUNT: int = 36
const HOTBAR_SIZE: int = 9

signal slot_changed(index: int)
signal selected_slot_changed(old: int, new: int)
## add() put count items in this slot (a new stack or a top-up).
signal items_added(index: int, count: int)
signal held_changed

var _slots: Array[ItemStack]
var _revision: int = 0
var _held: ItemStack
var selected_slot: int:
	set(value):
		assert(value >= 0)
		assert(value < HOTBAR_SIZE)
		var old: int = selected_slot
		selected_slot = value
		_revision += 1
		selected_slot_changed.emit(old, value)

func _init() -> void:
	_slots = []
	_slots.resize(SLOTS_COUNT)
	_slots.fill(null)
	selected_slot = 0

func get_slot(index: int) -> ItemStack:
	var slot: ItemStack = _slots.get(index)
	if not slot:
		return null
	return slot.duplicate()

## The stack on the cursor while the bag is open, or null. A copy: only the inventory changes it.
func get_held() -> ItemStack:
	if not _held:
		return null
	return _held.duplicate()

func click_slot(index: int, button: MouseButton) -> void:
	if button != MOUSE_BUTTON_LEFT and button != MOUSE_BUTTON_RIGHT:
		return
	var whole_stack: bool = button == MOUSE_BUTTON_LEFT
	var slot: ItemStack = get_slot(index)
	if not _held and not slot:
		return
	if not _held:
		_pick_up(index, slot, whole_stack)
	elif not slot or slot.item == _held.item:
		_put_down(index, slot, whole_stack)
	else:
		_swap_with_held(index, slot)

func return_held() -> int:
	if not _held:
		return 0
	var leftover: int = add(_held.item, _held.count)
	_set_held(_without(_held, _held.count - leftover))
	return leftover

func _pick_up(index: int, slot: ItemStack, whole_stack: bool) -> void:
	var amount: int = slot.count if whole_stack else ceili(slot.count / 2.0)
	_set_held(ItemStack.new(slot.item, amount))
	remove_from_slot(index, amount)

func _put_down(index: int, slot: ItemStack, whole_stack: bool) -> void:
	var slot_count: int = slot.count if slot else 0
	var space_available: int = _held.item.max_stack - slot_count
	var amount: int = mini(space_available, _held.count if whole_stack else 1)
	if amount == 0:
		return
	_set_slot(index, ItemStack.new(_held.item, slot_count + amount))
	_set_held(_without(_held, amount))

func _swap_with_held(index: int, slot: ItemStack) -> void:
	_set_slot(index, _held.duplicate())
	_set_held(slot)

static func _without(stack: ItemStack, amount: int) -> ItemStack:
	if stack.count == amount:
		return null
	return ItemStack.new(stack.item, stack.count - amount)

func get_selected() -> ItemStack:
	return get_slot(selected_slot)

func next_selected() -> void:
	if selected_slot == HOTBAR_SIZE - 1:
		selected_slot = 0
	else:
		selected_slot += 1

func previous_selected() -> void:
	if selected_slot == 0:
		selected_slot = HOTBAR_SIZE - 1
	else:
		selected_slot -= 1

## Returns the number of leftover items that could not be added when the inventory is full
func add(item: ItemDefinition, count: int) -> int:
	assert(item != null)
	assert(count >= 0)	
	
	var remaining: int = count
	## First, fill existing stacks
	for i: int in SLOTS_COUNT:
		if remaining == 0:
			return 0
		var slot: ItemStack = _slots[i]
		if slot and slot.item == item and slot.count < item.max_stack:
			var space_available: int = item.max_stack - slot.count
			var to_add: int = mini(space_available, remaining)
			var new_stack: ItemStack = slot.duplicate()
			new_stack.count += to_add
			_set_slot(i, new_stack)
			items_added.emit(i, to_add)
			remaining -= to_add

	## Then, fill empty slots
	for i: int in SLOTS_COUNT:
		if remaining == 0:
			return 0
		var slot: ItemStack = _slots[i]
		if not slot:
			var space_available: int = item.max_stack
			var to_add: int = mini(space_available, remaining)
			_set_slot(i, ItemStack.new(item, to_add))
			items_added.emit(i, to_add)
			remaining -= to_add

	return remaining
	
func remove_from_slot(index: int, count: int) -> void:
	var slot: ItemStack = _slots[index]
	assert(slot != null)
	assert(slot.count >= count)

	if slot.count == count:
		_set_slot(index, null)
		return
	
	var new_slot: ItemStack = slot.duplicate()
	new_slot.count -= count
	_set_slot(index, new_slot)

func count_of(item: ItemDefinition) -> int:
	var count: int = 0
	for slot in _slots:
		if slot and slot.item == item:
			count += slot.count
	return count

## Changes on every change of slots, selection or held stack: compare it to know whether to save.
func get_revision() -> int:
	return _revision

## Plain data for the save: item ids and counts, never objects.
func export_data() -> Dictionary:
	return {
		"selected_slot": selected_slot,
		"slots": _slots.map(_export_stack),
		"held": _export_stack(_held),
	}

## Replaces the content with saved data, applying the rules: unknown ids and counts below 1 load
## as empty slots, counts above max_stack are split, a held stack goes back into the slots.
func import_data(data: Dictionary) -> void:
	var to_add: Array[Array] = []
	var saved_slots: Variant = data.get("slots", [])
	if not saved_slots is Array:
		push_warning("Inventory: saved slots aren't a list, loaded an empty inventory")
		saved_slots = []
	if saved_slots.size() > SLOTS_COUNT:
		push_warning("Inventory: %d saved slots, only the first %d loaded" % [saved_slots.size(), SLOTS_COUNT])
	_set_held(null)
	for index: int in SLOTS_COUNT:
		var entry: Variant = saved_slots[index] if index < saved_slots.size() else null
		_set_slot(index, _import_stack(entry, to_add))
	var saved_held: ItemStack = _import_stack(data.get("held"), to_add)
	if saved_held:
		to_add.append([saved_held.item, saved_held.count])
	for pair: Array in to_add:
		var lost: int = add(pair[0], pair[1])
		if lost > 0:
			push_warning("Inventory: no room for %d %s from the save, lost" % [lost, pair[0].id])
	var saved_selected: Variant = data.get("selected_slot", 0)
	var selected: int = int(saved_selected) if saved_selected is float or saved_selected is int else 0
	selected_slot = clampi(selected, 0, HOTBAR_SIZE - 1)

static func _export_stack(stack: ItemStack) -> Variant:
	if not stack:
		return null
	return [String(stack.item.id), stack.count]

static func _import_stack(entry: Variant, to_add: Array[Array]) -> ItemStack:
	if entry == null:
		return null
	if not entry is Array or entry.size() != 2 or not entry[0] is String \
			or not (entry[1] is float or entry[1] is int):
		push_warning("Inventory: unreadable saved slot %s, loaded as empty" % [entry])
		return null
	var item: ItemDefinition = ItemRegistry.get_item(entry[0])
	if not item:
		push_warning("Inventory: saved item '%s' doesn't exist anymore, loaded as empty" % entry[0])
		return null
	var count: int = int(entry[1])
	if count < 1:
		push_warning("Inventory: saved count %d of %s is below 1, loaded as empty" % [count, item.id])
		return null
	if count > item.max_stack:
		push_warning("Inventory: saved count %d of %s is above max_stack %d, split" % [count, item.id, item.max_stack])
		to_add.append([item, count - item.max_stack])
	return ItemStack.new(item, mini(count, item.max_stack))

func _set_slot(index: int, stack: ItemStack) -> void:
	_slots[index] = stack
	_revision += 1
	slot_changed.emit(index)

func _set_held(stack: ItemStack) -> void:
	_held = stack
	_revision += 1
	held_changed.emit()
