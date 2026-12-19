@tool
class_name SurfaceEmitter extends RefCounted
## The vertex arrays of one mesh surface, filled by a subclass. Pure data, safe on a worker thread.

var _vertices: PackedVector3Array = PackedVector3Array()
var _normals: PackedVector3Array = PackedVector3Array()
var _uvs: PackedVector2Array = PackedVector2Array()
## Meaning depends on the surface's shader (see subclasses).
var _uvs2: PackedVector2Array = PackedVector2Array()

func is_empty() -> bool:
	return _vertices.is_empty()

## Indexed by Mesh.ARRAY_*, or an empty Array when there is nothing to draw.
func to_arrays() -> Array:
	if is_empty():
		return []
	var arrays: Array = []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = _vertices
	arrays[Mesh.ARRAY_NORMAL] = _normals
	arrays[Mesh.ARRAY_TEX_UV] = _uvs
	arrays[Mesh.ARRAY_TEX_UV2] = _uvs2
	return arrays
