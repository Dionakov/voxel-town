@tool
class_name Chunk extends MeshInstance3D

## Beyond this (blocks, from the camera to the chunk's center), plants aren't drawn. Keep it
## a chunk past the plant shader's fade_end: the corners of a chunk are ~14 blocks from its
## center, and the shader must have sunk them into the ground first.
const PLANT_DRAW_DISTANCE: float = 120.0

var block_material: Material = load("res://world/chunks/chunk_material.tres")
var plant_material: Material = load("res://world/chunks/plant_material.tres")
var water_material: Material = load("res://world/chunks/water_material.tres")

## Its own instance: shadows and draw distance are set per instance, not per surface.
var _plants: MeshInstance3D
var _water: MeshInstance3D

func _init() -> void:
	_plants = MeshInstance3D.new()
	_plants.name = "Plants"
	# Too many thin cutout quads for the shadow passes; they still receive shadows.
	_plants.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_plants.visibility_range_end = PLANT_DRAW_DISTANCE
	add_child(_plants)
	_water = MeshInstance3D.new()
	_water.name = "Water"
	_water.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(_water)


## Main thread only. Builds the arrays too; the World builds them on workers and calls apply_surfaces().
func rebuild(chunk_data: ChunkData, chunk_position: Vector3i = Vector3i.ZERO) -> void:
	apply_surfaces(ChunkMesher.build(chunk_data, chunk_position))

## Main thread only: creates the meshes and the collision shape from the surfaces built by ChunkMesher.
## (mesh.create_trimesh_shape() would read the mesh back from the RenderingServer, a call that
## waits for the main thread: from a worker, that's a deadlock when the main thread waits for it.)
func apply_surfaces(surfaces: ChunkSurfaces) -> void:
	mesh = _to_mesh(surfaces.blocks, block_material)
	_plants.mesh = _to_mesh(surfaces.plants, plant_material)
	_water.mesh = _to_mesh(surfaces.water, water_material)

	# Blocks only: plants and water don't collide. The mesh isn't indexed: every 3 vertices are already
	# one collision triangle.
	var shape: ConcavePolygonShape3D = ConcavePolygonShape3D.new()
	if not surfaces.blocks.is_empty():
		shape.set_faces(surfaces.blocks[Mesh.ARRAY_VERTEX])
	$StaticBody3D/CollisionShape3D.shape = shape

static func _to_mesh(arrays: Array, material: Material) -> ArrayMesh:
	if arrays.is_empty():
		return null
	var array_mesh: ArrayMesh = ArrayMesh.new()
	array_mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	array_mesh.surface_set_material(0, material)
	return array_mesh
