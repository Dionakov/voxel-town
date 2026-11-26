extends CanvasLayer

var loading_start_time_us: int

func _on_world_loaded(_world: World) -> void:
	print("Loaded for %.fms" % ((Time.get_ticks_usec() - loading_start_time_us) / 1000.0))
	hide()


func _on_world_loading() -> void:
	loading_start_time_us = Time.get_ticks_usec()
	show()
