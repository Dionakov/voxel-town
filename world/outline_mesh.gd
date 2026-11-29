class_name OutlineMesh extends Object

static func build(size: Vector3) -> Mesh:
	var arr_mesh: ArrayMesh = ArrayMesh.new()
	var arrays: Array = []
	arrays.resize(Mesh.ARRAY_MAX)
	var vertices: Array[Vector3] = [
		Vector3(0, 0, 0),	
		Vector3(1, 0, 0),	

		Vector3(0, 0, 0),	
		Vector3(0, 1, 0),	
		
		Vector3(1, 1, 0),	
		Vector3(0, 1, 0),	

		Vector3(1, 1, 0),	
		Vector3(1, 0, 0),	

		Vector3(0, 0, 1),	
		Vector3(1, 0, 1),	

		Vector3(0, 0, 1),	
		Vector3(0, 1, 1),	
		
		Vector3(1, 1, 1),	
		Vector3(0, 1, 1),	

		Vector3(1, 1, 1),	
		Vector3(1, 0, 1),	

		Vector3(0, 0, 0),	
		Vector3(0, 0, 1),	

		Vector3(1, 0, 0),	
		Vector3(1, 0, 1),	

		Vector3(1, 1, 0),	
		Vector3(1, 1, 1),	

		Vector3(0, 1, 0),	
		Vector3(0, 1, 1),	
	]

	for i in vertices.size():
		vertices[i] *= size

	arrays[Mesh.ARRAY_VERTEX] = PackedVector3Array(vertices)
	arr_mesh.add_surface_from_arrays(Mesh.PRIMITIVE_LINES, arrays)
	return arr_mesh
