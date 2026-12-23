@tool
class_name CubeEmitter extends SurfaceEmitter
## Block faces with ambient occlusion. UV2: x = texture layer, y = AO level (0..3).

## Debug (chunk lab): false = always split quads along the same diagonal.
## Static, so the lab can flip it without threading a parameter through Chunk and the jobs.
static var quad_flip_enabled: bool = true

## What every face of a kind shares, 6 vertices at once: appending whole arrays is much faster.
static var _normals_by_face: Array[PackedVector3Array] = []
static var _uvs_diagonal_02: PackedVector2Array
static var _uvs_diagonal_13: PackedVector2Array

var _blocks: PackedByteArray
var _opaque: PackedByteArray
var _ao_levels: PackedInt32Array = PackedInt32Array([0, 0, 0, 0])

static func _static_init() -> void:
	for face: int in CubeFaces.COUNT:
		var face_normals: PackedVector3Array = PackedVector3Array()
		face_normals.resize(6)
		face_normals.fill(CubeFaces.normals[face])
		_normals_by_face.append(face_normals)
	_uvs_diagonal_02 = _get_corner_uvs(CubeFaces.TRIANGLES_DIAGONAL_02)
	_uvs_diagonal_13 = _get_corner_uvs(CubeFaces.TRIANGLES_DIAGONAL_13)

static func _get_corner_uvs(triangles: PackedInt32Array) -> PackedVector2Array:
	var uvs: PackedVector2Array = PackedVector2Array()
	for corner: int in triangles:
		uvs.append(CubeFaces.CORNER_UVS[corner])
	return uvs

func _init(blocks: PackedByteArray) -> void:
	_blocks = blocks
	_opaque = BlockRegistry.get_opaque_table()

## block_origin: local position of the block, index: its index in ChunkData.blocks.
func add_face(block_origin: Vector3, index: int, face: int, layer: int) -> void:
	FaceAo.compute(_ao_levels, _blocks, _opaque, index, face)

	# Cut along the diagonal whose corners look most alike, so a dark corner doesn't bleed
	# along the diagonal.
	var triangles: PackedInt32Array = CubeFaces.TRIANGLES_DIAGONAL_02
	var uvs: PackedVector2Array = _uvs_diagonal_02
	if quad_flip_enabled and _ao_levels[1] + _ao_levels[3] > _ao_levels[0] + _ao_levels[2]:
		triangles = CubeFaces.TRIANGLES_DIAGONAL_13
		uvs = _uvs_diagonal_13

	var corner_start: int = face * 4
	for corner: int in triangles:
		_vertices.append(block_origin + CubeFaces.corner_positions[corner_start + corner])
		_uvs2.append(Vector2(layer, _ao_levels[corner]))
	_normals.append_array(_normals_by_face[face])
	_uvs.append_array(uvs)
