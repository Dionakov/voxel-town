@tool
class_name Hotbar extends Control

const item_slot_scene: PackedScene = preload("res://ui/hud/item_slot.tscn")

var _slots: Array[ItemSlot] = []
var _inventory: Inventory
var _name_tween: Tween

func _ready() -> void:
	$SelectedItemName.hide()
	$SelectedItemName.text = ""
	_slots.resize(Inventory.HOTBAR_SIZE)
	for i in Inventory.HOTBAR_SIZE:
		var item_slot: ItemSlot = item_slot_scene.instantiate()
		item_slot.mouse_filter = Control.MOUSE_FILTER_IGNORE
		$SlotContainer.add_child(item_slot)
		_slots[i] = item_slot

func bind(inventory: Inventory) -> void:
	if _inventory:
		_inventory.selected_slot_changed.disconnect(_on_inventory_selected_slot_changed)
		_inventory.slot_changed.disconnect(_on_inventory_slot_changed)
		_inventory.items_added.disconnect(_on_inventory_items_added)

	_inventory = inventory
	
	_inventory.selected_slot_changed.connect(_on_inventory_selected_slot_changed)
	_inventory.slot_changed.connect(_on_inventory_slot_changed)
	_inventory.items_added.connect(_on_inventory_items_added)

	redraw()

func redraw() -> void:
	for i in Inventory.HOTBAR_SIZE:
		_on_inventory_slot_changed(i)
		_slots[i].set_selected(i == _inventory.selected_slot)

func _on_inventory_selected_slot_changed(old: int, new: int) -> void:
	assert(old >= 0 and old < Inventory.HOTBAR_SIZE)
	assert(new >= 0 and new < Inventory.HOTBAR_SIZE)
	_slots[old].set_selected(false)
	_slots[new].set_selected(true)
	var selected_item: ItemStack = _inventory.get_selected()
	if selected_item:
		_show_selected_item_name(selected_item.item.display_name)
	else:
		_hide_selected_item_name()

func _hide_selected_item_name() -> void:
	if _name_tween:
		_name_tween.kill()
	$SelectedItemName.hide()

func _show_selected_item_name(text: String) -> void:
	var label: Label = $SelectedItemName
	label.text = text
	label.show()

	# Stop any fade that's still running, so quick hotbar scrolling doesn't stack tweens
	if _name_tween:
		_name_tween.kill()

	label.modulate.a = 1.0                      
	_name_tween = label.create_tween()
	_name_tween.tween_interval(1.5)            
	_name_tween.tween_property(label, "modulate:a", 0.0, 0.5)  
	_name_tween.tween_callback(label.hide)      


func _on_inventory_slot_changed(index: int) -> void:
	assert(index >= 0)
	if index >= Inventory.HOTBAR_SIZE:
		return
	
	var slot: ItemSlot = _slots[index]
	slot.show_stack(_inventory.get_slot(index))

func _on_inventory_items_added(index: int, _count: int) -> void:
	assert(index >= 0)
	if index >= Inventory.HOTBAR_SIZE:
		return
	var scale_tween: Tween = _slots[index].create_tween()
	scale_tween.tween_property(_slots[index], "scale", Vector2(1.0, 1.0), 0.15).from(Vector2(1.2, 1.2))
