extends ColorRect
## Tints the screen while the camera is under water.

@export var world: World

func _process(_delta: float) -> void:
	var camera: Camera3D = get_viewport().get_camera_3d()
	if camera == null:
		return
	var eye: Vector3 = camera.global_position
	var block: Vector3i = WorldCoords.world_to_block(eye)
	var is_surface: bool = not world.is_water(block + Vector3i.UP)
	visible = world.is_water(block) and (not is_surface or eye.y - block.y < WaterEmitter.SURFACE_HEIGHT)
