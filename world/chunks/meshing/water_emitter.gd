@tool
class_name WaterEmitter extends SurfaceEmitter
## The faces of water blocks that touch air or a see-through block. The surface sits below the
## block's top, so the banks show.

const SURFACE_HEIGHT: float = 0.85

func add_block(local: Vector3i, blocks: PackedByteArray, index: int, neighbor_offsets: PackedInt32Array) -> void:
	var opaque: PackedByteArray = BlockRegistry.get_opaque_table()
	var block_above: int = blocks[index + neighbor_offsets[BlockType.Face.TOP]]
	var height: float = 1.0 if block_above == BlockRegistry.WATER_ID else SURFACE_HEIGHT
	for face: int in CubeFaces.COUNT:
		var neighbor_id: int = blocks[index + neighbor_offsets[face]]
		if neighbor_id == BlockRegistry.WATER_ID:
			continue
		# The surface shows even under a block: there's a gap between them.
		if face != BlockType.Face.TOP and opaque[neighbor_id] == 1:
			continue
		_add_face(Vector3(local), face, height)

func _add_face(block_origin: Vector3, face: int, height: float) -> void:
	for corner: int in CubeFaces.TRIANGLES_DIAGONAL_02:
		var position: Vector3 = CubeFaces.corner_positions[face * 4 + corner]
		position.y *= height
		_vertices.append(block_origin + position)
		_normals.append(CubeFaces.normals[face])
		_uvs.append(CubeFaces.CORNER_UVS[corner])
		_uvs2.append(Vector2.ZERO)
