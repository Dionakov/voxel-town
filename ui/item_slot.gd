@tool
class_name ItemSlot extends PanelContainer

@export var selected_border_color: Color = Color.WHITE

@export_tool_button("Fill for editor") var fill_for_editor: Callable = func(): 
	show_stack(ItemStack.new(ItemRegistry.get_item("stone"), 100))

var not_selected_border_color: Color

func _ready() -> void:
	add_theme_stylebox_override("panel", get_theme_stylebox("panel").duplicate())
	var style_box: StyleBoxFlat = get_theme_stylebox("panel") as StyleBoxFlat
	not_selected_border_color = style_box.border_color

func show_stack(stack: ItemStack) -> void:
	if not stack:
		$Count.text = ""
		$Icon.texture = null
	else:
		$Count.text = count_text(stack.count)
		$Icon.texture = stack.item.icon

static func count_text(count: int) -> String:
	return "" if count == 1 else "%d" % count

func set_selected(selected: bool) -> void:
	var style_box: StyleBoxFlat = get_theme_stylebox("panel") as StyleBoxFlat
	if selected:
		style_box.border_color = selected_border_color
	else:
		style_box.border_color = not_selected_border_color
