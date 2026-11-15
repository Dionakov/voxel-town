@tool
extends EditorScript

func _run() -> void:
	var world: World = EditorInterface.get_edited_scene_root().get_node("World") as World
	world._ready()
	print(world._to_local_position(Vector3i(0, 0, 0)))
