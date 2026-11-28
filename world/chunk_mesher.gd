@tool
class_name ChunkMesher extends RefCounted


const face_directions: Dictionary[BlockType.Face, Vector3] = {
	BlockType.Face.TOP: Vector3(0, 1, 0),
	BlockType.Face.BOTTOM: Vector3(0, -1, 0),
	BlockType.Face.FRONT: Vector3(0, 0, 1),
	BlockType.Face.BACK: Vector3(0, 0, -1),
	BlockType.Face.LEFT: Vector3(-1, 0, 0),
	BlockType.Face.RIGHT: Vector3(1, 0, 0),
}

## The 6 vertices (2 triangles) of a face, in the FRONT face's local space.
const face_template_coords: PackedVector3Array = [
	# top-left triangle
	Vector3(0, 0, 0),
	Vector3(0, 1, 0),
	Vector3(1, 1, 0),
	# bottom-right triangle
	Vector3(0, 0, 0),
	Vector3(1, 1, 0),
	Vector3(1, 0, 0),
]

## UVs matching face_template_coords, vertex by vertex. Identical for every face.
const face_uvs: PackedVector2Array = [
	# top-left triangle
	Vector2(0, 1),
	Vector2(0, 0),
	Vector2(1, 0),
	# bottom-right triangle
	Vector2(0, 1),
	Vector2(1, 0),
	Vector2(1, 1),
]

## For each face: face_template_coords already rotated into place, relative to the block origin.
## Computed once, when the class loads, by _static_init().
static var face_corner_coords: Dictionary[BlockType.Face, PackedVector3Array] = {}

static func _static_init() -> void:
	var corner_coords_by_face: Dictionary[BlockType.Face, PackedVector3Array] = {}
	for face: BlockType.Face in BlockType.Face.values():
		var corner_coords: PackedVector3Array = PackedVector3Array()
		for local_coords: Vector3 in face_template_coords:
			corner_coords.append(_face_coords_to_front(local_coords, face))
		corner_coords_by_face[face] = corner_coords
	face_corner_coords = corner_coords_by_face

static func _face_coords_to_front(local_coords: Vector3, face: BlockType.Face) -> Vector3:
	var x = local_coords.x
	var y = local_coords.y
	var z = local_coords.z
	match face:
		BlockType.Face.TOP:
			return Vector3(x, z + 1, -y)
		BlockType.Face.BOTTOM:
			return Vector3(x, -z, y - 1)
		BlockType.Face.FRONT:
			return local_coords
		BlockType.Face.BACK:
			return Vector3(1 - x, y, -z - 1)
		BlockType.Face.LEFT:
			return Vector3(-z, y, x - 1)
		BlockType.Face.RIGHT:
			return Vector3(z + 1, y, -x)
		var unknown:
			printerr("Unknown face ", unknown)
			return local_coords

# State of one build_mesh() call: the chunk being meshed and the output arrays.
# Each array is one "column" of per-vertex data: index i in each one belongs to vertex i.
var _chunk_data: ChunkData
var _vertices: PackedVector3Array = PackedVector3Array()
var _normals: PackedVector3Array = PackedVector3Array()
var _uvs: PackedVector2Array = PackedVector2Array()
var _uvs2: PackedVector2Array = PackedVector2Array() # texture layer
var quads: int = 0

func _init(chunk_data: ChunkData) -> void:
	_chunk_data = chunk_data

func _add_face(block_coords: Vector3i, face: BlockType.Face, block_type: int) -> void:
	if block_type == ChunkData.AIR_ID:
		return

	# Face culling
	var neighbor_block_type: int = _chunk_data.get_block(block_coords + Vector3i(face_directions[face]))
	if BlockRegistry.is_opaque(neighbor_block_type):
		return

	var block_origin: Vector3 = Vector3(block_coords)
	var normal: Vector3 = face_directions[face]
	var layer: int = BlockRegistry.get_type(block_type).face_texture_layers[face]
	for corner_coords: Vector3 in face_corner_coords[face]:
		_vertices.append(block_origin + corner_coords + Vector3(0, 0, 1))
		_normals.append(normal)
		_uvs2.append(Vector2(layer, 0))
	_uvs.append_array(face_uvs)

	quads += 1

func _add_block(block_coords: Vector3i, block_type: int) -> void:
	for face: BlockType.Face in BlockType.Face.values():
		_add_face(block_coords, face as BlockType.Face, block_type)

## Pure data, safe on a worker thread: no Resource or server calls.
## Returns the surface arrays (indexed by Mesh.ARRAY_*), or an empty Array when there is nothing to draw.
func build_arrays() -> Array:
	quads = 0

	for z in ChunkData.CHUNK_SIZE:
		for x in ChunkData.CHUNK_SIZE:
			for y in ChunkData.CHUNK_SIZE:
				var coords: Vector3i = Vector3i(x, y, z)
				_add_block(coords, _chunk_data.get_block(coords))

	if _vertices.size() == 0:
		return []

	var arrays: Array = []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = _vertices
	arrays[Mesh.ARRAY_NORMAL] = _normals
	arrays[Mesh.ARRAY_TEX_UV] = _uvs
	arrays[Mesh.ARRAY_TEX_UV2] = _uvs2
	return arrays

## Main thread only (tests, labs).
func build_mesh() -> ArrayMesh:
	return ChunkMesher.arrays_to_mesh(build_arrays())

static func arrays_to_mesh(arrays: Array) -> ArrayMesh:
	var arr_mesh: ArrayMesh = ArrayMesh.new()
	if not arrays.is_empty():
		arr_mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	return arr_mesh

func get_vertex_count() -> int:
	return quads * 6
