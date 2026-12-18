@tool
class_name BlockMesher extends RefCounted

const MATERIAL: ShaderMaterial = preload("res://world/chunks/chunk_material.tres")
const FULL_LIGHT_AO: int = 3
const CENTER_OFFSET: Vector3 = Vector3(0.5, 0.5, 0.5)

## Same vertex layout as ChunkMesher (UV2 = texture layer, AO level), so the chunk material draws it
## exactly like a block in the world. The cube is 1 unit wide and centred on the origin.
static func mesh_block(block: BlockType) -> ArrayMesh:
	var vertices: PackedVector3Array = PackedVector3Array()
	var normals: PackedVector3Array = PackedVector3Array()
	var uvs: PackedVector2Array = PackedVector2Array()
	var uvs2: PackedVector2Array = PackedVector2Array()

	for face: int in ChunkMesher.FACE_COUNT:
		var normal: Vector3 = Vector3(ChunkMesher.FACE_NORMALS[face])
		var layer: int = block.face_texture_layers[face]
		for corner: int in ChunkMesher.TRIANGLES_DIAGONAL_02:
			vertices.append(ChunkMesher.to_face_space(ChunkMesher.CORNERS[corner], face as BlockType.Face) - CENTER_OFFSET)
			normals.append(normal)
			uvs.append(ChunkMesher.CORNER_UVS[corner])
			uvs2.append(Vector2(layer, FULL_LIGHT_AO))

	var arrays: Array = []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = vertices
	arrays[Mesh.ARRAY_NORMAL] = normals
	arrays[Mesh.ARRAY_TEX_UV] = uvs
	arrays[Mesh.ARRAY_TEX_UV2] = uvs2
	var mesh: ArrayMesh = ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	mesh.surface_set_material(0, MATERIAL)
	return mesh
