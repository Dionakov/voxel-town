@tool
class_name BlockType extends Resource

## Assigned by BlockRegistry at startup, never saved: saves name blocks, not ids.
var id: int = -1
## The file name without extension, assigned by BlockRegistry. Stable, unlike id.
var key: StringName
## The average color of the faces, computed by BlockRegistry.
var particle_color: Color = Color.GRAY

@export var name: String
@export var is_solid: bool
@export var is_opaque: bool
## Ignored by resource nodes: their purity decides (get_hardness()).
@export var hardness: float
@export var face_texture_layers: Dictionary[Face, int] = {
	Face.TOP: 0,
	Face.BOTTOM: 0,
	Face.FRONT: 0,
	Face.BACK: 0,
	Face.LEFT: 0,
	Face.RIGHT: 0
}
## Drawn as bright at night as by day. It does not light what is around it.
@export var glows: bool = false
@export var drops: Array[Drop] = []
@export var tool_kind: ToolStats.Kind
@export var needs_tool: bool
@export var resource_node: ResourceNodeType = null
@export var is_chunk_meshed: bool = true
@export var shape: Shape = Shape.CUBE
## CROSS only: one is picked per block from its position. Empty = the TOP face layer.
@export var plant_texture_layers: Array[int] = []
## Placing a block while aiming at this one replaces it instead of placing next to it.
@export var is_replaceable: bool = false

enum Shape {
	CUBE,
	## Two crossed quads (tall grass): no collision, sways in the wind.
	CROSS,
	## Water: no collision, drawn see-through, with a surface a little below the block's top.
	LIQUID,
}

enum Face {
	TOP,
	BOTTOM,
	FRONT,
	BACK,
	LEFT,
	RIGHT
}

## For a preloaded constant: GDScript reads CONSTANT.id while compiling, before it's assigned.
func get_id() -> int:
	return id

func get_hardness() -> float:
	return resource_node.hardness() if resource_node else hardness
