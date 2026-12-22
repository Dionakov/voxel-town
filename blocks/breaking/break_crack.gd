class_name BreakCrack extends MeshInstance3D

const BURST_SIZE: int = 2
## When a resource node gives its ore.
const ORE_BURST_SIZE: int = 6
## How far outside the block center particles spawn (0.5 = on the face), so they don't clip into it.
const FACE_OFFSET: float = 0.51
## Side of the box of blocks uploaded to the particle shader for collisions, centered on the target.
## Particles leaving it stop colliding: they barely travel 2 blocks, so 8 is plenty.
const COLLISION_SIZE: int = 8
const COLLISION_HALF_SIZE: int = 4

@export var world: World
@export var particle_speed_min: float = 1.0
@export var particle_speed_max: float = 2.0

@onready var _particles: GPUParticles3D = $ParticlesEmitter
@onready var _timer: Timer = $BurstTimer

var shader_material: ShaderMaterial
## Color of the block being broken; each burst is emitted with it and keeps it.
var _burst_color: Color = Color.WHITE
var _face_normal: Vector3i = Vector3i.BACK
var _target_position: Vector3i

var _particle_material: ShaderMaterial
## One R8 image per z slice; reused on every rebuild.
var _collision_images: Array[Image] = []
var _collision_texture: ImageTexture3D = ImageTexture3D.new()
## Block the collision box is centered on; null until the first build.
var _collision_center: Variant = null
var _last_progress: float = 0.0

func _ready() -> void:
	top_level = true
	shader_material = (mesh as BoxMesh).material as ShaderMaterial
	_timer.timeout.connect(func() -> void: _emit_burst(BURST_SIZE, _burst_color))
	shader_material.set_shader_parameter("progress", 0.0)

	for z: int in COLLISION_SIZE:
		_collision_images.append(Image.create_empty(COLLISION_SIZE, COLLISION_SIZE, false, Image.FORMAT_R8))
	_collision_texture.create(Image.FORMAT_R8, COLLISION_SIZE, COLLISION_SIZE, COLLISION_SIZE, false, _collision_images)
	_particle_material = _particles.process_material as ShaderMaterial
	_particle_material.set_shader_parameter("solid_blocks", _collision_texture)


## Uploads which blocks around center are solid, for the particle shader's collisions.
## 512 lookups: only call it when the target or the blocks around it change.
func _update_collision(center: Vector3i) -> void:
	_collision_center = center
	var origin: Vector3i = center - Vector3i.ONE * COLLISION_HALF_SIZE
	for z: int in COLLISION_SIZE:
		var image: Image = _collision_images[z]
		for y: int in COLLISION_SIZE:
			for x: int in COLLISION_SIZE:
				var solid: bool = world.is_solid(origin + Vector3i(x, y, z))
				image.set_pixel(x, y, Color.RED if solid else Color.BLACK)
	_collision_texture.update(_collision_images)
	_particle_material.set_shader_parameter("solid_origin", origin)
	_particle_material.set_shader_parameter("collision_enabled", true)


func _on_block_interactor_target_changed(target: VoxelRaycast.Hit) -> void:
	if not target.no_hit:
		_face_normal = target.normal
		_target_position = target.position


@warning_ignore("shadowed_variable_base_class")
func _on_block_interactor_break_progress_changed(position: Vector3i, progress: float, block_type: BlockType) -> void:
	# A resource node shakes instead (Boulder): the crack cube fits a block. Its progress is about
	# the anchor, underground: the particles leave from the block that's aimed at.
	var is_node: bool = block_type != null and block_type.resource_node != null
	if is_node:
		position = _target_position
	shader_material.set_shader_parameter("progress", 0.0 if is_node else progress)
	global_position = Vector3(position) + Vector3(0.5, 0.5, 0.5)

	if block_type:
		_burst_color = block_type.particle_color

	# Rebuild when aiming at another block, and when breaking stops: if the block just broke,
	# its hole must stop being solid so the particles can fall into it.
	var broke_or_stopped: bool = progress == 0.0 and _last_progress > 0.0
	if _collision_center != position or broke_or_stopped:
		_update_collision(position)
	_last_progress = progress

	if progress > 0.0:
		if _timer.is_stopped():
			_timer.start()
	else:
		_timer.stop()


func _on_block_interactor_node_mined(block_type: BlockType) -> void:
	_emit_burst(ORE_BURST_SIZE, block_type.resource_node.crystal_color)


func _emit_burst(size: int, color: Color) -> void:
	var normal: Vector3 = Vector3(_face_normal)
	# The face spans the two axes other than the normal's axis.
	var normal_axis: int = _face_normal.abs().max_axis_index()
	for i: int in size:
		var local_pos: Vector3 = normal * FACE_OFFSET
		for axis: int in 3:
			if axis != normal_axis:
				local_pos[axis] = randf_range(-0.5, 0.5)
		var xform: Transform3D = Transform3D(Basis(), global_position + local_pos)
		var velocity: Vector3 = normal * randf_range(particle_speed_min, particle_speed_max)
		_particles.emit_particle(xform, velocity, color, Color.WHITE,
			GPUParticles3D.EMIT_FLAG_POSITION | GPUParticles3D.EMIT_FLAG_VELOCITY | GPUParticles3D.EMIT_FLAG_COLOR)
