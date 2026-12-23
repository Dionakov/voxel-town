@tool
class_name AirEffect extends Resource
## What floats in the air of a biome: snow, petals, embers.

@export var color: Color = Color.WHITE
@export var size: float = 0.08
## In the air around the player at the same time.
@export var amount: int = 200
## Blocks per second.
@export var velocity: Vector3 = Vector3(0, -1, 0)
## How much each one strays from the common path.
@export var wander: float = 0.5
@export var lifetime_seconds: float = 8.0
## Above 0 it shines in the dark.
@export var glow: float = 0.0
@export var is_night_only: bool = false
