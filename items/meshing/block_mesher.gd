@tool
class_name BlockMesher extends RefCounted

const MATERIAL: ShaderMaterial = preload("res://world/chunks/chunk_material.tres")
const FULL_LIGHT_AO: int = 3
const CENTER_OFFSET: Vector3 = Vector3(0.5, 0.5, 0.5)

## Same vertex layout as CubeEmitter (UV2 = texture layer, AO level), so the chunk material draws it
## exactly like a block in the world. The cube is 1 unit wide and centred on the origin.
static func mesh_block(block: BlockType) -> ArrayMesh:
	var vertices: PackedVector3Array = PackedVector3Array()
	var normals: PackedVector3Array = PackedVector3Array()
	var uvs: PackedVector2Array = PackedVector2Array()
	var uvs2: PackedVector2Array = PackedVector2Array()

	for face: int in CubeFaces.COUNT:
		var normal: Vector3 = CubeFaces.normals[face]
		var layer: int = block.face_texture_layers[face]
		for corner: int in CubeFaces.TRIANGLES_DIAGONAL_02:
			vertices.append(CubeFaces.corner_positions[face * 4 + corner] - CENTER_OFFSET)
			normals.append(normal)
			uvs.append(CubeFaces.CORNER_UVS[corner])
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
