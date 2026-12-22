@tool
class_name ChamberTheme extends Resource
## The look of the chamber at the end of a cave.

## Replaces the rock around the chamber and its tunnel. Null = the rock that was there.
@export var lining: BlockType
## Set in the lining here and there.
@export var gem: BlockType
@export_range(0.0, 1.0) var gem_chance: float = 0.04
## Chance of each per floor block.
@export var floor_plants: Dictionary[BlockType, float] = {}
## A ring of pool_block around the node.
@export var has_pool: bool = false
@export var pool_block: BlockType = preload("res://blocks/data/water.tres")
