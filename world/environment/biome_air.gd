class_name BiomeAir extends Node3D
## Fills the air around the player with the effect of the biome they stand in, and tints the sky.
## Nothing falls through a roof: the collider, which looks at the blocks from above, stops it.

const CHECK_SECONDS: float = 0.5
const AREA: Vector3 = Vector3(16, 8, 16)
## Follows the player in steps, because each move renders the collider again.
const COLLIDER_STEP: float = 2.0
## Deeper under the surface than this, the air is empty.
const MAX_DEPTH: int = 4
const SKY_CHANGE_PER_SECOND: float = 0.4
const NIGHT_END: float = 0.23
const NIGHT_START: float = 0.77

@export var world: World
@export var player: Player
@export var time_of_day: TimeOfDay
@export var day_sky: DaySky

@onready var _collider: GPUParticlesCollisionHeightField3D = $Collider

var _emitters: Dictionary[AirEffect, GPUParticles3D] = {}
var _seconds_since_check: float = CHECK_SECONDS
var _sky_tint: Color = Color.TRANSPARENT

func _process(delta: float) -> void:
	_seconds_since_check += delta
	day_sky.tint = day_sky.tint.lerp(_sky_tint, minf(delta * SKY_CHANGE_PER_SECOND, 1.0))
	if world.is_loading or _seconds_since_check < CHECK_SECONDS:
		return
	_seconds_since_check = 0.0
	_collider.global_position = player.position.snapped(Vector3.ONE * COLLIDER_STEP)
	_sky_tint = world.get_biome(WorldCoords.world_to_block(player.position)).sky_tint
	var current: AirEffect = _get_effect_or_null()
	if current and not _emitters.has(current):
		_emitters[current] = _create_emitter(current)
	for effect: AirEffect in _emitters:
		_emitters[effect].emitting = effect == current
		_emitters[effect].global_position = player.position

func _get_effect_or_null() -> AirEffect:
	var block: Vector3i = WorldCoords.world_to_block(player.position)
	if block.y < world.terrain_generator.get_surface_height(block.x, block.z) - MAX_DEPTH:
		return null
	var effect: AirEffect = world.get_biome(block).air_effect
	var is_night: bool = time_of_day.time_of_day < NIGHT_END or time_of_day.time_of_day > NIGHT_START
	return null if effect and effect.is_night_only and not is_night else effect

func _create_emitter(effect: AirEffect) -> GPUParticles3D:
	var movement: ParticleProcessMaterial = ParticleProcessMaterial.new()
	movement.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_BOX
	movement.emission_box_extents = AREA
	# Starts upwind, so that the path of a particle passes by the player.
	movement.emission_shape_offset = -effect.velocity * effect.lifetime_seconds / 2.0
	movement.direction = effect.velocity.normalized()
	movement.spread = 10.0
	movement.initial_velocity_min = effect.velocity.length() * 0.8
	movement.initial_velocity_max = effect.velocity.length() * 1.2
	movement.gravity = Vector3.ZERO
	movement.turbulence_enabled = effect.wander > 0.0
	movement.turbulence_noise_strength = effect.wander
	movement.turbulence_influence_min = 0.02
	movement.turbulence_influence_max = 0.08
	movement.scale_min = 0.6
	movement.collision_mode = ParticleProcessMaterial.COLLISION_HIDE_ON_CONTACT

	var look: StandardMaterial3D = StandardMaterial3D.new()
	look.albedo_color = effect.color
	look.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	look.billboard_keep_scale = true
	# One right in front of the eyes would hide the view.
	look.distance_fade_mode = BaseMaterial3D.DISTANCE_FADE_PIXEL_DITHER
	look.distance_fade_min_distance = 1.0
	look.distance_fade_max_distance = 3.0
	if effect.glow > 0.0:
		look.emission_enabled = true
		look.emission = effect.color
		look.emission_energy_multiplier = effect.glow

	var quad: QuadMesh = QuadMesh.new()
	quad.size = Vector2.ONE * effect.size
	quad.material = look

	var emitter: GPUParticles3D = GPUParticles3D.new()
	emitter.amount = effect.amount
	emitter.lifetime = effect.lifetime_seconds
	emitter.preprocess = effect.lifetime_seconds
	emitter.process_material = movement
	emitter.draw_pass_1 = quad
	emitter.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	emitter.visibility_aabb = AABB(-AREA * 2.0, AREA * 4.0)
	emitter.collision_base_size = effect.size
	add_child(emitter)
	return emitter
