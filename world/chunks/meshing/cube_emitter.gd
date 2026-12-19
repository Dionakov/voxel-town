@tool
class_name CubeEmitter extends SurfaceEmitter
## Block faces with ambient occlusion. UV2: x = texture layer, y = AO level (0..3).

## Debug (chunk lab): false = always split quads along the same diagonal (Part 4.3).
## Static, so the lab can flip it without threading a parameter through Chunk and the jobs.
static var quad_flip_enabled: bool = true

var _blocks: PackedByteArray
var _opaque: PackedByteArray
var _ao_levels: PackedInt32Array = PackedInt32Array([0, 0, 0, 0])

func _init(blocks: PackedByteArray) -> void:
	_blocks = blocks
	_opaque = BlockRegistry.get_opaque_table()

## block_origin: local position of the block, index: its index in ChunkData.blocks.
func add_face(block_origin: Vector3, index: int, face: int, layer: int) -> void:
	FaceAo.compute(_ao_levels, _blocks, _opaque, index, face)

	# Cut along the diagonal whose corners look most alike, so a dark corner doesn't bleed
	# along the diagonal.
	var triangles: PackedInt32Array = CubeFaces.TRIANGLES_DIAGONAL_02
	if quad_flip_enabled and _ao_levels[1] + _ao_levels[3] > _ao_levels[0] + _ao_levels[2]:
		triangles = CubeFaces.TRIANGLES_DIAGONAL_13

	var normal: Vector3 = CubeFaces.normals[face]
	var corner_start: int = face * 4
	for corner: int in triangles:
		_vertices.append(block_origin + CubeFaces.corner_positions[corner_start + corner])
		_normals.append(normal)
		_uvs.append(CubeFaces.CORNER_UVS[corner])
		_uvs2.append(Vector2(layer, _ao_levels[corner]))
