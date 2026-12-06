@tool
class_name SunAndMoon extends DirectionalLight3D

const DAY_START_LIGHT_ANGLE: float = deg_to_rad(0)
const DAY_END_LIGHT_ANGLE: float = deg_to_rad(-180)

@export var time_of_day: TimeOfDay

@export var angle_curve: Curve
# Sample by elevation
@export var sun_energy: Curve
@export var sun_color: Gradient
@export var moon_energy: Curve
@export var moon_color: Gradient

var is_daytime: bool
var sun_angle: float

func _process(_delta: float) -> void:
	var time: float = time_of_day.time_of_day
	sun_angle = deg_to_rad(angle_curve.sample(time))

	is_daytime = sun_angle == clampf(sun_angle, DAY_END_LIGHT_ANGLE, DAY_START_LIGHT_ANGLE)
		
	if is_daytime:
		rotation.x = sun_angle
		var elevation: float = get_sun_elevation()
		light_energy = sun_energy.sample(elevation)
		light_color = sun_color.sample(elevation)
	else:
		rotation.x = sun_angle + DAY_END_LIGHT_ANGLE
		var elevation: float = get_moon_elevation()
		light_energy = moon_energy.sample(elevation)
		light_color = moon_color.sample(elevation)

## Unit vector from the ground toward the body the light follows (sun by day, moon by night).
func get_direction_to_light() -> Vector3:
	return global_basis.z

## Unit vector toward the sun, day or night.
func get_sun_direction() -> Vector3:
	return get_direction_to_light() if is_daytime else -get_direction_to_light()

## Unit vector toward the moon, day or night (always opposite the sun).
func get_moon_direction() -> Vector3:
	return -get_sun_direction()

## Sine of the sun's elevation: 1 at the zenith, 0 on the horizon, negative below it.
func get_sun_elevation() -> float:
	return get_sun_direction().y

## Sine of the moon's elevation: 1 at the zenith, 0 on the horizon, negative below it.
func get_moon_elevation() -> float:
	return get_moon_direction().y
