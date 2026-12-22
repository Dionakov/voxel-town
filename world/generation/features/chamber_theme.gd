@tool
class_name ChamberTheme extends Resource
## The look of the chamber at the end of a cave.

## Replaces the rock around the chamber and its tunnel. Null = the rock that was there.
@export var lining: BlockType
## Chance of each per floor block.
@export var floor_plants: Dictionary[BlockType, float] = {}
## A ring of water around the node.
@export var has_pool: bool = false
