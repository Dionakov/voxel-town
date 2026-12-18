@tool
class_name BagScreen extends Control

const ITEM_SLOT_SCENE: PackedScene = preload("res://ui/hud/item_slot.tscn")

@export_tool_button("Fill for editor") var fill_for_editor: Callable = _fill_for_editor

var _slots: Array[ItemSlot] = []
var _inventory: Inventory

func _ready() -> void:
	$HeldStack.hide()
	_slots.resize(Inventory.SLOTS_COUNT)
	for i in Inventory.SLOTS_COUNT:
		var slot: ItemSlot = ITEM_SLOT_SCENE.instantiate()
		slot.gui_input.connect(_on_slot_gui_input.bind(i))
		if i < Inventory.HOTBAR_SIZE:
			$Panel/HotbarSlots.add_child(slot)
		else:
			$Panel/BagSlots.add_child(slot)
		_slots[i] = slot
	if not Engine.is_editor_hint():
		hide()
	else:
		_fill_for_editor()

func _process(_delta: float) -> void:
	if $HeldStack.visible:
		$HeldStack.set_global_position(get_global_mouse_position() - $HeldStack.size / 2.0)
	

func _fill_for_editor() -> void:
	var inventory: Inventory = Inventory.new()
	inventory.add(ItemRegistry.get_item("stone"), 57)
	inventory.add(ItemRegistry.get_item("dirt"), 999)
	bind(inventory)

func _input(event: InputEvent) -> void:
	if Engine.is_editor_hint():
		return
	if event.is_action_pressed("toggle_inventory"):
		if visible:
			close()
		else:
			open()
		get_viewport().set_input_as_handled()
	elif event.is_action_pressed("ui_cancel") and visible:
		close()
		get_viewport().set_input_as_handled()

func open() -> void:
	show()
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE

func close() -> void:
	hide()
	_inventory.return_held()
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

func bind(inventory: Inventory) -> void:
	if _inventory:
		_inventory.slot_changed.disconnect(_on_inventory_slot_changed)
		_inventory.held_changed.disconnect(_on_inventory_held_changed)
	_inventory = inventory
	_inventory.slot_changed.connect(_on_inventory_slot_changed)
	_inventory.held_changed.connect(_on_inventory_held_changed)
	redraw()

func redraw() -> void:
	for i in Inventory.SLOTS_COUNT:
		_on_inventory_slot_changed(i)
	_on_inventory_held_changed()

func _on_slot_gui_input(event: InputEvent, index: int) -> void:
	if event is InputEventMouseButton and event.is_pressed():
		_inventory.click_slot(index, event.button_index)
	
func _on_inventory_slot_changed(index: int) -> void:
	assert(index >= 0)
	assert(index < Inventory.SLOTS_COUNT)
	
	var slot: ItemSlot = _slots[index]
	slot.show_stack(_inventory.get_slot(index))

func _on_inventory_held_changed() -> void:
	var held: ItemStack = _inventory.get_held()
	if not held:
		$HeldStack.hide()
		$HeldStack/Icon.texture = null
		$HeldStack/Label.text = ""
	else:
		$HeldStack.show()
		$HeldStack/Icon.texture = held.item.icon
		$HeldStack/Label.text = ItemSlot.count_text(held.count)
