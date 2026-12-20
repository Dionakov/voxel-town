class_name HandBob extends Node3D

@export var player: Player
@export var stride_length: float = 2.0
@export var amplitude: Vector2 = Vector2(0.012, 0.018)
@export var blend_speed: float = 10.0
@export var max_strength: float = 1.5

var _rest_position: Vector3
var _phase: float = 0.0
var _strength: float = 0.0

func _ready() -> void:
	_rest_position = position

func _process(delta: float) -> void:
	var horizontal_speed: float = Vector2(player.velocity.x, player.velocity.z).length()
	var is_walking: bool = player.is_on_floor() and not player.is_fly_mode
	var target_strength: float = minf(horizontal_speed / player.walk_speed, max_strength) if is_walking else 0.0
	_strength = lerpf(_strength, target_strength, 1.0 - exp(-blend_speed * delta))

	if _strength < 0.001:
		_phase = 0.0
	else:
		_phase = fmod(_phase + horizontal_speed * delta / stride_length * TAU, TAU)

	# One phase cycle is two steps: the sway goes left then right, and abs() makes the hand dip on each step.
	var bob: Vector3 = Vector3(sin(_phase) * amplitude.x, -absf(cos(_phase)) * amplitude.y + amplitude.y, 0.0)
	position = _rest_position + bob * _strength
