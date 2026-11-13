@tool
extends EditorScript

func _run() -> void:
	BlockRegistry._static_init()
	for i in range(4):
		print("BlockType id ", i, " is ", BlockRegistry.get_type(i).name, " and uses layers ", BlockRegistry.get_type(i).face_texture_layers)

	var chunk: ChunkData = ChunkData.new()
	chunk.fill_for_testing()
	
	for y in range(16):
		print(chunk.get_block(Vector3i(0, y, 0)),
			chunk.get_block(Vector3i(1, y, 0)),
			chunk.get_block(Vector3i(0, y, 1)))
