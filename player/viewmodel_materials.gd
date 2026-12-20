class_name ViewmodelMaterials extends RefCounted

## Pulls the held item close enough to the camera to stay in front of a wall the player is pressed against
## (collision box half-width 0.3), while staying past the camera's near plane.
const Z_CLIP_SCALE: float = 0.3

static var _copies: Dictionary[Material, Material] = {}
static var _default: StandardMaterial3D

## The source material is shared with the world or the icons, so the held item gets its own copy.
static func for_material(source: Material) -> Material:
	if not source:
		if not _default:
			_default = StandardMaterial3D.new()
			_configure(_default)
		return _default
	if not _copies.has(source):
		var copy: Material = source.duplicate()
		_configure(copy)
		_copies[source] = copy
	return _copies[source]

static func _configure(material: Material) -> void:
	if material is BaseMaterial3D:
		var base: BaseMaterial3D = material as BaseMaterial3D
		base.use_z_clip_scale = true
		base.z_clip_scale = Z_CLIP_SCALE
	elif material is ShaderMaterial:
		(material as ShaderMaterial).set_shader_parameter("z_clip_scale", Z_CLIP_SCALE)
	else:
		push_warning("ViewmodelMaterials: %s can't be drawn in front of walls" % material)
