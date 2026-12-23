@tool
class_name TreeSpecies extends Resource

enum Canopy {
	## Two wide leaf layers and a small one on top.
	ROUND,
	## Rings that shrink towards a pointed top, almost down to the ground.
	CONE,
	## A tall narrow column of leaves.
	COLUMN,
	## One wide flat layer and a smaller one on top.
	FLAT,
	## A bare trunk, such as a cactus.
	NONE,
	## Two very wide layers on a tall trunk, with strands of leaves hanging from them.
	HANGING,
}

@export var log_block: BlockType
@export var leaves_block: BlockType
@export var canopy: Canopy
@export var min_trunk_height: int = 4
@export var max_trunk_height: int = 6
