@tool
class_name CubeFaces extends Object
## The geometry of a 1-unit cube's faces, shared by every mesher that draws blocks.

const COUNT: int = 6

## Indexed by BlockType.Face.
const NORMALS: Array[Vector3i] = [
	Vector3i(0, 1, 0),  # TOP
	Vector3i(0, -1, 0), # BOTTOM
	Vector3i(0, 0, 1),  # FRONT
	Vector3i(0, 0, -1), # BACK
	Vector3i(-1, 0, 0), # LEFT
	Vector3i(1, 0, 0),  # RIGHT
]

## The 4 corners of a face, in the FRONT face's local space, going around the quad.
const CORNERS: PackedVector3Array = [
	Vector3(0, 0, 0),
	Vector3(0, 1, 0),
	Vector3(1, 1, 0),
	Vector3(1, 0, 0),
]
const CORNER_UVS: PackedVector2Array = [
	Vector2(0, 1),
	Vector2(0, 0),
	Vector2(1, 0),
	Vector2(1, 1),
]
## The 2 triangles of a quad, as corner indices (same winding for both).
## Cut along corner 0 - corner 2:
const TRIANGLES_DIAGONAL_02: PackedInt32Array = [0, 1, 2, 0, 2, 3]
## Cut along corner 1 - corner 3 (the "flipped" quad):
const TRIANGLES_DIAGONAL_13: PackedInt32Array = [1, 2, 3, 0, 1, 3]

## [face * 4 + corner]: corner position relative to the block origin.
static var corner_positions: PackedVector3Array
## [face]: NORMALS as Vector3.
static var normals: PackedVector3Array

static func _static_init() -> void:
	corner_positions = PackedVector3Array()
	normals = PackedVector3Array()
	for face: int in COUNT:
		normals.append(Vector3(NORMALS[face]))
		for corner: Vector3 in CORNERS:
			corner_positions.append(to_face_space(corner, face as BlockType.Face))

## Moves a point from the FRONT face's local space to the given face, relative to the block origin.
static func to_face_space(local_coords: Vector3, face: BlockType.Face) -> Vector3:
	var x: float = local_coords.x
	var y: float = local_coords.y
	var z: float = local_coords.z
	match face:
		BlockType.Face.TOP:
			return Vector3(x, z + 1, 1 - y)
		BlockType.Face.BOTTOM:
			return Vector3(x, -z, y)
		BlockType.Face.FRONT:
			return Vector3(x, y, z + 1)
		BlockType.Face.BACK:
			return Vector3(1 - x, y, -z)
		BlockType.Face.LEFT:
			return Vector3(-z, y, x)
		BlockType.Face.RIGHT:
			return Vector3(z + 1, y, 1 - x)
	printerr("Unknown face ", face)
	return local_coords
