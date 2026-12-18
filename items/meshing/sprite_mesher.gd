@tool
class_name SpriteMesher extends RefCounted
## Extrudes a flat item sprite (tools, sticks...) into a thin 3D mesh.

const ALPHA_THRESHOLD: float = 0.5
const THICKNESS: float = 4.0

var _vertices: PackedVector3Array = []
var _normals: PackedVector3Array = []
var _uvs: PackedVector2Array = []
var _image: Image

static func mesh_texture(texture: Texture2D) -> ArrayMesh:
	var image: Image = get_texture_image(texture)
	var mesh: ArrayMesh = SpriteMesher.new().from_image(image)
	mesh.surface_set_material(0, create_material(ImageTexture.create_from_image(image)))
	return mesh

## 3D materials ignore an AtlasTexture's region, and its get_image() fails on compressed atlases
static func get_texture_image(texture: Texture2D) -> Image:
	if texture is AtlasTexture:
		var atlas_texture: AtlasTexture = texture
		return get_texture_image(atlas_texture.atlas).get_region(Rect2i(atlas_texture.region))
	var image: Image = texture.get_image()
	if image.is_compressed():
		image.decompress()
	return image

static func create_material(texture: Texture2D) -> StandardMaterial3D:
	var material: StandardMaterial3D = StandardMaterial3D.new()
	material.albedo_texture = texture
	material.texture_filter = BaseMaterial3D.TEXTURE_FILTER_NEAREST
	material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA_SCISSOR
	material.alpha_scissor_threshold = ALPHA_THRESHOLD
	return material

## The mesh is 1 unit wide, centred on the origin, one pixel thick, facing +Z.
func from_image(image: Image) -> ArrayMesh:
	_vertices.clear()
	_normals.clear()
	_uvs.clear()
	_image = image
	if _image.is_compressed():
		_image = image.duplicate()
		_image.decompress()

	var width: int = _image.get_width()
	var height: int = _image.get_height()
	var pixel: Vector2 = Vector2(1.0 / width, 1.0 / height)
	var z: float = pixel.x * THICKNESS / 2.0

	## Front & Back faces are a single quad each taking advantage of transparency
	_add_quad(Vector3(-0.5, 0.5, z), Vector3(0.5, 0.5, z), Vector3(-0.5, -0.5, z), Vector3(0.5, -0.5, z),
			Vector3.BACK, Vector2(0, 0), Vector2(1, 0), Vector2(0, 1), Vector2(1, 1))
	_add_quad(Vector3(0.5, 0.5, -z), Vector3(-0.5, 0.5, -z), Vector3(0.5, -0.5, -z), Vector3(-0.5, -0.5, -z),
			Vector3.FORWARD, Vector2(1, 0), Vector2(0, 0), Vector2(1, 1), Vector2(0, 1))

	## Sides are per-pixel, wherever an opaque pixel borders a transparent one
	for y in height:
		for x in width:
			if not _is_opaque(x, y):
				continue
			var left: float = x * pixel.x - 0.5
			var right: float = left + pixel.x
			var top: float = 0.5 - y * pixel.y
			var bottom: float = top - pixel.y
			var uv: Vector2 = (Vector2(x, y) + Vector2(0.5, 0.5)) * pixel

			if not _is_opaque(x - 1, y):
				_add_quad(Vector3(left, top, -z), Vector3(left, top, z),
						Vector3(left, bottom, -z), Vector3(left, bottom, z),
						Vector3.LEFT, uv, uv, uv, uv)
			if not _is_opaque(x + 1, y):
				_add_quad(Vector3(right, top, z), Vector3(right, top, -z),
						Vector3(right, bottom, z), Vector3(right, bottom, -z),
						Vector3.RIGHT, uv, uv, uv, uv)
			if not _is_opaque(x, y - 1):
				_add_quad(Vector3(left, top, -z), Vector3(right, top, -z),
						Vector3(left, top, z), Vector3(right, top, z),
						Vector3.UP, uv, uv, uv, uv)
			if not _is_opaque(x, y + 1):
				_add_quad(Vector3(left, bottom, z), Vector3(right, bottom, z),
						Vector3(left, bottom, -z), Vector3(right, bottom, -z),
						Vector3.DOWN, uv, uv, uv, uv)

	var arrays: Array = []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = _vertices
	arrays[Mesh.ARRAY_NORMAL] = _normals
	arrays[Mesh.ARRAY_TEX_UV] = _uvs
	var arr_mesh: ArrayMesh = ArrayMesh.new()
	arr_mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	return arr_mesh

func _is_opaque(x: int, y: int) -> bool:
	if x < 0 or y < 0 or x >= _image.get_width() or y >= _image.get_height():
		return false
	return _image.get_pixel(x, y).a >= ALPHA_THRESHOLD

## a, b, c, d = top-left, top-right, bottom-left, bottom-right as seen from outside
func _add_quad(a: Vector3, b: Vector3, c: Vector3, d: Vector3, normal: Vector3,
		uv_a: Vector2, uv_b: Vector2, uv_c: Vector2, uv_d: Vector2) -> void:
	_vertices.append_array([c, a, b, c, b, d])
	_uvs.append_array([uv_c, uv_a, uv_b, uv_c, uv_b, uv_d])
	for i in 6:
		_normals.append(normal)
