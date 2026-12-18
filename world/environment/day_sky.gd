@tool
class_name DaySky extends Node
## Drives the procedural sky's colors from the clock. Sampled by time (not elevation)
## so twilight colors can show while the sun is still below the horizon.

@export var clock: TimeOfDay
@export var env: WorldEnvironment
@export var zenith_colors: Gradient
@export var horizon_colors: Gradient

func _process(_delta: float) -> void:
	var time_of_day: float = clock.time_of_day
	var sky_material = env.environment.sky.sky_material as ShaderMaterial
	var horizon_color = horizon_colors.sample(time_of_day)

	sky_material.set_shader_parameter("zenith_color", zenith_colors.sample(time_of_day))
	sky_material.set_shader_parameter("horizon_color", horizon_color)
	sky_material.set_shader_parameter("ground_bottom_color", horizon_color.darkened(0.5))
	sky_material.set_shader_parameter("ground_horizon_color", horizon_color)

	var sun_direction: Vector3 = $SunPivot/SunAndMoon.get_sun_direction()
	sky_material.set_shader_parameter("sun_direction", sun_direction)
	sky_material.set_shader_parameter("moon_direction", $SunPivot/SunAndMoon.get_moon_direction())

	var sun_basis: Basis = Basis($SunPivot.global_basis.x, $SunPivot/SunAndMoon.sun_angle)
	sky_material.set_shader_parameter("sky_rotation", sun_basis)
