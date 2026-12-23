@tool
class_name ResourceNodeType extends Resource

const BASE_HARDNESS: float = 4.0

enum Purity { IMPURE, NORMAL, PURE }

@export var kind: StringName
@export var purity: Purity
@export var crystal_color: Color
@export var rock_layer: int
@export var is_cave_only: bool = false

func multiplier() -> float:
	match purity:
		Purity.IMPURE: return 0.5
		Purity.NORMAL: return 1.0
		Purity.PURE: return 2.0
	printerr("Unknown purity ", purity)
	return 1.0

func hardness() -> float:
	return BASE_HARDNESS / multiplier()
