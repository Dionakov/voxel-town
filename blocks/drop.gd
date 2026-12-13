class_name Drop extends Resource

@export var item_id: StringName
@export var min_count: int = 1
@export var max_count: int = 1
@export_range(0.0, 1.0) var chance: float = 1.0
