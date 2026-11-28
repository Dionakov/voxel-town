@tool
extends EditorScript

func _run() -> void:
	print(WorldCoords.block_to_local(Vector3i(0, 0, 0)))
