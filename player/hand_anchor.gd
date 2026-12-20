class_name HandAnchor extends Node3D

@export var player: Player
@export_group("Walk bob")
@export var stride_length: float = 2.0
@export var amplitude: Vector2 = Vector2(0.012, 0.018)
@export var blend_speed: float = 10.0
@export var max_strength: float = 1.5
@export_group("FOV")
@export var reference_fov: float = 75.0
@export_range(0.0, 1.0) var fov_compensation: float = 1.0

var _rest_transform: Transform3D
var _phase: float = 0.0
var _strength: float = 0.0
@onready var _camera: Camera3D = get_parent() as Camera3D

func _ready() -> void:
	_rest_transform = transform

func _process(delta: float) -> void:
	var bob: Vector3 = _walk_bob(delta)
	transform = Transform3D(Basis.from_scale(_fov_scale()), Vector3.ZERO) * _rest_transform.translated(bob)

func _walk_bob(delta: float) -> Vector3:
	var horizontal_speed: float = Vector2(player.velocity.x, player.velocity.z).length()
	var is_walking: bool = player.is_on_floor() and not player.is_fly_mode
	var target_strength: float = minf(horizontal_speed / player.walk_speed, max_strength) if is_walking else 0.0
	_strength = lerpf(_strength, target_strength, 1.0 - exp(-blend_speed * delta))

	if _strength < 0.001:
		_phase = 0.0
	else:
		_phase = fmod(_phase + horizontal_speed * delta / stride_length * TAU, TAU)

	# One phase cycle is two steps: the sway goes left then right, and abs() makes the hand dip on each step.
	return Vector3(sin(_phase) * amplitude.x, -absf(cos(_phase)) * amplitude.y + amplitude.y, 0.0) * _strength

## Spreading the hand out sideways as much as a wider FOV squeezes the view keeps it looking the same on screen.
func _fov_scale() -> Vector3:
	var widening: float = tan(deg_to_rad(_camera.fov) / 2.0) / tan(deg_to_rad(reference_fov) / 2.0)
	var k: float = lerpf(1.0, widening, fov_compensation)
	return Vector3(k, k, 1.0)
