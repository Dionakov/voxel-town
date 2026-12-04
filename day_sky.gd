extends Node

@export var clock: TimeOfDay
@export var sky_material: ProceduralSkyMaterial
@export var zenith_colors: Gradient
@export var horizon_colors: Gradient

func _process(_delta: float) -> void:
	var time_of_day = clock.time_of_day
	sky_material.sky_top_color = zenith_colors.sample(time_of_day)
	sky_material.sky_horizon_color = horizon_colors.sample(time_of_day)
	sky_material.ground_bottom_color = sky_material.sky_horizon_color.darkened(0.5)
	sky_material.ground_horizon_color = sky_material.sky_horizon_color.darkened(0.1)
