@tool
extends EditorScript

func _run() -> void:
	print(World._to_chunk_position(Vector3(0, 14, 0)))
	print(World._to_local_position(Vector3(0, 14, 0)))
