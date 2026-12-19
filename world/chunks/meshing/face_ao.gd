@tool
class_name FaceAo extends Object
## Ambient occlusion of a block face's 4 corners, from the blocks on the face's air side.

## [face * 8 + slot]: index offsets in ChunkData.blocks of the 8 blocks around the block in front
## of the face, going around: slot 2k is the diagonal block of corner k, slot 2k + 1 the side block
## shared by corners k and k + 1.
static var _ring_offsets: PackedInt32Array

static func _static_init() -> void:
	_ring_offsets = PackedInt32Array()
	for face: int in CubeFaces.COUNT:
		var normal: Vector3i = CubeFaces.NORMALS[face]
		# Directions from the face center to each corner (0 on the normal's axis): their
		# non-zero axes point at the corner's 2 side blocks, their sum at its corner block.
		var face_center: Vector3 = Vector3(0.5, 0.5, 0.5) + Vector3(normal) * 0.5
		var corner_directions: Array[Vector3i] = []
		for corner: int in 4:
			var position: Vector3 = CubeFaces.corner_positions[face * 4 + corner]
			corner_directions.append(Vector3i((position - face_center).sign()))

		for corner: int in 4:
			var direction: Vector3i = corner_directions[corner]
			var next_direction: Vector3i = corner_directions[(corner + 1) % 4]
			# Two neighbor corners differ on one axis: the side they share keeps the other one.
			var side: Vector3i = Vector3i(
				direction.x if direction.x == next_direction.x else 0,
				direction.y if direction.y == next_direction.y else 0,
				direction.z if direction.z == next_direction.z else 0)
			_ring_offsets.append(ChunkData.index_offset(normal + direction))
			_ring_offsets.append(ChunkData.index_offset(normal + side))

## AO level of one vertex from the 3 blocks it touches on the air side of its face.
## 3 = fully open, 0 = darkest. With both sides solid, the corner block is hidden: always 0.
static func vertex_ao(side1: bool, side2: bool, corner: bool) -> int:
	if side1 and side2:
		return 0
	return 3 - (int(side1) + int(side2) + int(corner))

## Writes the AO level of each corner of the face of the block at index into levels (size 4).
static func compute(levels: PackedInt32Array, blocks: PackedByteArray, opaque: PackedByteArray, index: int, face: int) -> void:
	var ring: int = face * 8
	var corner_0: bool = opaque[blocks[index + _ring_offsets[ring]]] == 1
	var side_01: bool = opaque[blocks[index + _ring_offsets[ring + 1]]] == 1
	var corner_1: bool = opaque[blocks[index + _ring_offsets[ring + 2]]] == 1
	var side_12: bool = opaque[blocks[index + _ring_offsets[ring + 3]]] == 1
	var corner_2: bool = opaque[blocks[index + _ring_offsets[ring + 4]]] == 1
	var side_23: bool = opaque[blocks[index + _ring_offsets[ring + 5]]] == 1
	var corner_3: bool = opaque[blocks[index + _ring_offsets[ring + 6]]] == 1
	var side_30: bool = opaque[blocks[index + _ring_offsets[ring + 7]]] == 1
	levels[0] = vertex_ao(side_30, side_01, corner_0)
	levels[1] = vertex_ao(side_01, side_12, corner_1)
	levels[2] = vertex_ao(side_12, side_23, corner_2)
	levels[3] = vertex_ao(side_23, side_30, corner_3)
