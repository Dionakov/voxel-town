@tool
class_name ChunkMesher extends RefCounted

## Debug (chunk lab): false = always split quads along the same diagonal (Part 4.3).
## Static, so the lab can flip it without threading a parameter through Chunk and the jobs.
static var quad_flip_enabled: bool = true

const FACE_COUNT: int = 6

## Indexes of build_arrays()' result. Each surface has its own material.
const SURFACE_BLOCKS: int = 0
const SURFACE_PLANTS: int = 1
const SURFACE_COUNT: int = 2

const PLANT_HALF_WIDTH: float = 0.6
const PLANT_MAX_OFFSET: float = 0.2
const PLANT_MIN_HEIGHT: float = 0.7
const PLANT_MAX_HEIGHT: float = 1.0
const PLANT_MAX_TWIST: float = PI / 8.0

## Indexed by BlockType.Face.
const FACE_NORMALS: Array[Vector3i] = [
	Vector3i(0, 1, 0),  # TOP
	Vector3i(0, -1, 0), # BOTTOM
	Vector3i(0, 0, 1),  # FRONT
	Vector3i(0, 0, -1), # BACK
	Vector3i(-1, 0, 0), # LEFT
	Vector3i(1, 0, 0),  # RIGHT
]

## Index step in ChunkData.blocks for +1 on each axis (see ChunkData.coords_to_index()).
const STRIDE_Y: int = 1
const STRIDE_X: int = ChunkData.DATA_SIZE
const STRIDE_Z: int = ChunkData.DATA_SIZE * ChunkData.DATA_SIZE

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

## Tables computed once by _static_init(), indexed by face (and corner / ring slot).
## [face * 4 + corner]: corner position relative to the block origin.
static var _corner_positions: PackedVector3Array
## [face]: index offset, in ChunkData.blocks, of the block in front of the face (its air side).
static var _neighbor_offsets: PackedInt32Array
## [face * 8 + slot]: index offsets of the 8 blocks around the block in front of the face, going
## around: slot 2k is the diagonal block of corner k, slot 2k + 1 the side block shared by
## corners k and k + 1. So corner k reads slots 2k - 1 and 2k + 1 (sides) and 2k (corner).
static var _ring_offsets: PackedInt32Array
## [face]: FACE_NORMALS as Vector3, for the normal array.
static var _normals_by_face: PackedVector3Array

static func _static_init() -> void:
	_corner_positions = PackedVector3Array()
	_neighbor_offsets = PackedInt32Array()
	_ring_offsets = PackedInt32Array()
	_normals_by_face = PackedVector3Array()
	for face: int in FACE_COUNT:
		var normal: Vector3i = FACE_NORMALS[face]
		_normals_by_face.append(Vector3(normal))
		_neighbor_offsets.append(_index_offset(normal))

		# Directions from the face center to each corner (0 on the normal's axis): their
		# non-zero axes point at the corner's 2 side blocks, their sum at its corner block.
		var face_center: Vector3 = Vector3(0.5, 0.5, 0.5) + Vector3(normal) * 0.5
		var corner_directions: Array[Vector3i] = []
		for corner: Vector3 in CORNERS:
			var position: Vector3 = to_face_space(corner, face as BlockType.Face)
			_corner_positions.append(position)
			corner_directions.append(Vector3i((position - face_center).sign()))

		for corner: int in 4:
			var direction: Vector3i = corner_directions[corner]
			var next_direction: Vector3i = corner_directions[(corner + 1) % 4]
			# Two neighbor corners differ on one axis: the side they share keeps the other one.
			var side: Vector3i = Vector3i(
				direction.x if direction.x == next_direction.x else 0,
				direction.y if direction.y == next_direction.y else 0,
				direction.z if direction.z == next_direction.z else 0)
			_ring_offsets.append(_index_offset(normal + direction))
			_ring_offsets.append(_index_offset(normal + side))

static func _index_offset(offset: Vector3i) -> int:
	return offset.x * STRIDE_X + offset.y * STRIDE_Y + offset.z * STRIDE_Z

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

## AO level of one vertex from the 3 blocks it touches on the air side of its face.
## 3 = fully open, 0 = darkest. With both sides solid, the corner block is hidden: always 0.
static func vertex_ao(side1: bool, side2: bool, corner: bool) -> int:
	if side1 and side2:
		return 0
	return 3 - (int(side1) + int(side2) + int(corner))

var _chunk_data: ChunkData
## The plants' random look comes from their world position, not the local one: otherwise every
## chunk would repeat the same pattern.
var _chunk_origin: Vector3i
var _vertices: PackedVector3Array = PackedVector3Array()
var _normals: PackedVector3Array = PackedVector3Array()
var _uvs: PackedVector2Array = PackedVector2Array()
## x: texture layer, y: AO level (0..3).
var _uvs2: PackedVector2Array = PackedVector2Array()
var _plant_vertices: PackedVector3Array = PackedVector3Array()
var _plant_normals: PackedVector3Array = PackedVector3Array()
var _plant_uvs: PackedVector2Array = PackedVector2Array()
## x: texture layer, y: random 0..1 per plant (wind phase).
var _plant_uvs2: PackedVector2Array = PackedVector2Array()
var quads: int = 0

func _init(chunk_data: ChunkData, chunk_position: Vector3i = Vector3i.ZERO) -> void:
	_chunk_data = chunk_data
	_chunk_origin = chunk_position * ChunkData.CHUNK_SIZE

## Pure data, safe on a worker thread: no Resource or server calls.
## Returns one entry per surface (SURFACE_*): its arrays indexed by Mesh.ARRAY_*, or an empty
## Array when it has nothing. Returns an empty Array when no surface has anything to draw.
func build_arrays() -> Array:
	quads = 0
	_vertices.clear()
	_normals.clear()
	_uvs.clear()
	_uvs2.clear()
	_plant_vertices.clear()
	_plant_normals.clear()
	_plant_uvs.clear()
	_plant_uvs2.clear()

	# Locals: much faster than members or static lookups in the hot loop.
	var blocks: PackedByteArray = _chunk_data.blocks
	var opaque: PackedByteArray = BlockRegistry.get_opaque_table()
	var chunk_meshed: PackedByteArray = BlockRegistry.get_chunk_meshed_table()
	var shapes: PackedByteArray = BlockRegistry.get_shape_table()
	var face_layers: PackedInt32Array = BlockRegistry.get_face_layer_table()
	var neighbor_offsets: PackedInt32Array = _neighbor_offsets

	# Only the chunk's own blocks are meshed. Their neighbors (and the AO ring, 1 more block
	# sideways) never leave the padding, so blocks[] is read directly, without bound checks.
	for z: int in ChunkData.CHUNK_SIZE:
		for x: int in ChunkData.CHUNK_SIZE:
			var column_index: int = ChunkData.coords_to_index(Vector3i(x, 0, z))
			for y: int in ChunkData.CHUNK_SIZE:
				var index: int = column_index + y
				var block_id: int = blocks[index]
				if block_id == ChunkData.AIR_ID or chunk_meshed[block_id] == 0:
					continue
				if shapes[block_id] == BlockType.Shape.CROSS:
					_add_plant(Vector3i(x, y, z), block_id)
					continue
				for face: int in FACE_COUNT:
					if opaque[blocks[index + neighbor_offsets[face]]] == 1:
						continue
					_add_face(Vector3(x, y, z), index, face, face_layers[block_id * FACE_COUNT + face], blocks, opaque)

	if _vertices.is_empty() and _plant_vertices.is_empty():
		return []

	var surfaces: Array = []
	surfaces.resize(SURFACE_COUNT)
	surfaces[SURFACE_BLOCKS] = _to_surface_arrays(_vertices, _normals, _uvs, _uvs2)
	surfaces[SURFACE_PLANTS] = _to_surface_arrays(_plant_vertices, _plant_normals, _plant_uvs, _plant_uvs2)
	return surfaces

static func _to_surface_arrays(vertices: PackedVector3Array, normals: PackedVector3Array, uvs: PackedVector2Array, uvs2: PackedVector2Array) -> Array:
	if vertices.is_empty():
		return []
	var arrays: Array = []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = vertices
	arrays[Mesh.ARRAY_NORMAL] = normals
	arrays[Mesh.ARRAY_TEX_UV] = uvs
	arrays[Mesh.ARRAY_TEX_UV2] = uvs2
	return arrays

## Two quads crossed in an X, with a random texture, offset, height and twist per block.
func _add_plant(local: Vector3i, block_id: int) -> void:
	var random: int = hash(_chunk_origin + local)
	var layers: PackedInt32Array = BlockRegistry.get_plant_layers(block_id)
	var layer: int = layers[random % layers.size()]
	var offset_x: float = (_random_unit(random, 4) - 0.5) * 2.0 * PLANT_MAX_OFFSET
	var offset_z: float = (_random_unit(random, 12) - 0.5) * 2.0 * PLANT_MAX_OFFSET
	var height: float = lerpf(PLANT_MIN_HEIGHT, PLANT_MAX_HEIGHT, _random_unit(random, 20))
	var twist: float = (_random_unit(random, 28) - 0.5) * 2.0 * PLANT_MAX_TWIST
	var phase: float = _random_unit(random, 36)

	var base_center: Vector3 = Vector3(local) + Vector3(0.5 + offset_x, 0.0, 0.5 + offset_z)
	var up: Vector3 = Vector3(0.0, height, 0.0)
	for quad: int in 2:
		var angle: float = PI / 4.0 + twist + quad * PI / 2.0
		var half_width: Vector3 = Vector3(cos(angle), 0.0, sin(angle)) * PLANT_HALF_WIDTH
		var corners: Array[Vector3] = [
			base_center - half_width,
			base_center - half_width + up,
			base_center + half_width + up,
			base_center + half_width,
		]
		for corner: int in TRIANGLES_DIAGONAL_02:
			_plant_vertices.append(corners[corner])
			# Up, not the quad's own normal: lit like the ground under it, from every side.
			_plant_normals.append(Vector3.UP)
			_plant_uvs.append(CORNER_UVS[corner])
			_plant_uvs2.append(Vector2(layer, phase))

## 0..1 from 8 bits of a hash.
static func _random_unit(random: int, shift: int) -> float:
	return ((random >> shift) & 0xFF) / 255.0

func _add_face(block_origin: Vector3, index: int, face: int, layer: int, blocks: PackedByteArray, opaque: PackedByteArray) -> void:
	# Read the 8 blocks around the face's air neighbor once: the 4 corners share them.
	var ring_start: int = face * 8
	var ring: Array[bool] = [false, false, false, false, false, false, false, false]
	for slot: int in 8:
		ring[slot] = opaque[blocks[index + _ring_offsets[ring_start + slot]]] == 1

	var ao: PackedInt32Array = PackedInt32Array([
		vertex_ao(ring[7], ring[1], ring[0]),
		vertex_ao(ring[1], ring[3], ring[2]),
		vertex_ao(ring[3], ring[5], ring[4]),
		vertex_ao(ring[5], ring[7], ring[6]),
	])

	# Quad flip (C3): cut along the diagonal whose corners look most alike, so a dark
	# corner doesn't bleed along the diagonal.
	var triangles: PackedInt32Array = TRIANGLES_DIAGONAL_02
	if quad_flip_enabled and ao[1] + ao[3] > ao[0] + ao[2]:
		triangles = TRIANGLES_DIAGONAL_13

	var normal: Vector3 = _normals_by_face[face]
	var corner_start: int = face * 4
	for corner: int in triangles:
		_vertices.append(block_origin + _corner_positions[corner_start + corner])
		_normals.append(normal)
		_uvs.append(CORNER_UVS[corner])
		_uvs2.append(Vector2(layer, ao[corner]))
	quads += 1

## Main thread only (tests, labs).
func build_mesh() -> ArrayMesh:
	return ChunkMesher.arrays_to_mesh(build_arrays())

## Skips empty surfaces: a surface's index in the mesh isn't its SURFACE_* index. materials,
## when given, is indexed by SURFACE_*.
static func arrays_to_mesh(surfaces: Array, materials: Array[Material] = []) -> ArrayMesh:
	var arr_mesh: ArrayMesh = ArrayMesh.new()
	for kind: int in surfaces.size():
		var arrays: Array = surfaces[kind]
		if arrays.is_empty():
			continue
		arr_mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
		if kind < materials.size():
			arr_mesh.surface_set_material(arr_mesh.get_surface_count() - 1, materials[kind])
	return arr_mesh

func get_vertex_count() -> int:
	return quads * 6
