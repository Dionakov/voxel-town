extends CanvasLayer

var loading_start_time_us: int

func _on_world_loaded(_world: World) -> void:
	print("Loaded for %.fms" % ((Time.get_ticks_usec() - loading_start_time_us) / 1000.0))
	var fade: Tween = self.create_tween()
	fade.tween_method(func(progress: float): 
		($ColorRect.material as ShaderMaterial).set_shader_parameter("appear_progress", progress),
		0.0, 1.0, 0.25)
	fade.finished.connect(hide)


func _on_world_loading() -> void:
	loading_start_time_us = Time.get_ticks_usec()
	show()
