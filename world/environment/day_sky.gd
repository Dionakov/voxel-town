@tool
class_name DaySky extends Node
## Drives the procedural sky's colors from the clock. Sampled by time (not elevation)
## so twilight colors can show while the sun is still below the horizon.

@export var clock: TimeOfDay
@export var env: WorldEnvironment
@export var zenith_colors: Gradient
@export var horizon_colors: Gradient

const ZENITH_TINT_SHARE: float = 0.5

## Set by the biome. The alpha says how much of it to mix in.
var tint: Color = Color.TRANSPARENT

func _process(_delta: float) -> void:
	var time_of_day: float = clock.time_of_day
	var sky_material = env.environment.sky.sky_material as ShaderMaterial
	var horizon_color = _apply_tint(horizon_colors.sample(time_of_day), tint.a)

	sky_material.set_shader_parameter("zenith_color", _apply_tint(zenith_colors.sample(time_of_day), tint.a * ZENITH_TINT_SHARE))
	sky_material.set_shader_parameter("horizon_color", horizon_color)
	sky_material.set_shader_parameter("ground_bottom_color", horizon_color.darkened(0.5))
	sky_material.set_shader_parameter("ground_horizon_color", horizon_color)

	var sun_direction: Vector3 = $SunPivot/SunAndMoon.get_sun_direction()
	sky_material.set_shader_parameter("sun_direction", sun_direction)
	sky_material.set_shader_parameter("moon_direction", $SunPivot/SunAndMoon.get_moon_direction())

	var sun_basis: Basis = Basis($SunPivot.global_basis.x, $SunPivot/SunAndMoon.sun_angle)
	sky_material.set_shader_parameter("sky_rotation", sun_basis)

## As bright as the color was, so that nights stay dark.
func _apply_tint(color: Color, strength: float) -> Color:
	var brightness: float = maxf(color.r, maxf(color.g, color.b))
	return color.lerp(Color(tint.r * brightness, tint.g * brightness, tint.b * brightness), strength)
