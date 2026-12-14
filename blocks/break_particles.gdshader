// Particle shader for the block-breaking debris.
// Replaces the ParticleProcessMaterial, whose process() rewrites COLOR from a uniform
// every frame: that recolored every live particle whenever the block type changed.
// Here COLOR is only set once in start(), so each particle keeps the color it was emitted with.
// Position, velocity and color come from GPUParticles3D.emit_particle() in break_crack.gd.
shader_type particles;

/// Used only when a particle is emitted without EMIT_FLAG_COLOR.
uniform vec4 default_color : source_color = vec4(1.0);
/// 0 = every particle lives the full lifetime, 1 = lifetimes vary between 0 and full.
uniform float lifetime_randomness : hint_range(0.0, 1.0) = 0.21;
/// Speed lost per second (same meaning as ParticleProcessMaterial's damping).
uniform float damping = 1.737;
/// Acceleration in world space, in units per second squared (ParticleProcessMaterial's default).
uniform vec3 gravity = vec3(0.0, -9.8, 0.0);

// --- Collision with the voxel world ---
// break_crack.gd uploads a small box of the world around the broken block:
// one texel per block, red = 1 for solid. solid_origin is the world block at texel (0, 0, 0).
uniform bool collision_enabled = false;
uniform sampler3D solid_blocks : filter_nearest;
uniform ivec3 solid_origin;
/// Half the particle's size, so it rests on the surface instead of sinking halfway in.
uniform float particle_radius = 0.05;
/// Share of the speed kept (and reversed) when hitting a block. 0 = stops dead.
uniform float bounce : hint_range(0.0, 1.0) = 0.25;
/// Below this speed a hit doesn't bounce, so resting particles don't jitter.
uniform float min_bounce_speed = 0.5;

bool is_solid(vec3 world_position) {
	ivec3 cell = ivec3(floor(world_position)) - solid_origin;
	ivec3 size = textureSize(solid_blocks, 0);
	// Outside the uploaded box: treat as air
	if (any(lessThan(cell, ivec3(0))) || any(greaterThanEqual(cell, size))) {
		return false;
	}
	return texelFetch(solid_blocks, cell, 0).r > 0.5;
}

float rand_from_seed(inout uint seed) {
	int k;
	int s = int(seed);
	if (s == 0) {
		s = 305420679;
	}
	k = s / 127773;
	s = 16807 * (s - k * 127773) - 2836 * k;
	if (s < 0) {
		s += 2147483647;
	}
	seed = uint(s);
	return float(seed % uint(65536)) / 65535.0;
}

uint hash(uint x) {
	x = ((x >> uint(16)) ^ x) * uint(73244475);
	x = ((x >> uint(16)) ^ x) * uint(73244475);
	x = (x >> uint(16)) ^ x;
	return x;
}

void start() {
	if (RESTART_COLOR) {
		COLOR = default_color;
	}
	if (RESTART_VELOCITY) {
		VELOCITY = vec3(0.0);
	}
	if (RESTART_ROT_SCALE) {
		TRANSFORM[0] = vec4(1.0, 0.0, 0.0, 0.0);
		TRANSFORM[1] = vec4(0.0, 1.0, 0.0, 0.0);
		TRANSFORM[2] = vec4(0.0, 0.0, 1.0, 0.0);
	}
	uint seed = hash(NUMBER + uint(1) + RANDOM_SEED);
	CUSTOM.y = 0.0; // age, as a fraction of LIFETIME
	CUSTOM.w = 1.0 - lifetime_randomness * rand_from_seed(seed); // this particle's share of LIFETIME
}

void process() {
	CUSTOM.y += DELTA / LIFETIME;
	if (CUSTOM.y > CUSTOM.w) {
		ACTIVE = false;
	}
	// The engine moves TRANSFORM by VELOCITY after process(); we only change the velocity.
	// Damping also slows the fall, so particles fall at roughly (|gravity| - damping).
	float speed = length(VELOCITY);
	if (speed > 0.0) {
		VELOCITY = VELOCITY / speed * max(speed - damping * DELTA, 0.0);
	}
	VELOCITY += gravity * DELTA;

	if (collision_enabled) {
		// Move one axis at a time and block only the axis that would enter a solid block:
		// a particle landing on the ground keeps sliding sideways, one hitting a wall keeps falling.
		vec3 next_position = TRANSFORM[3].xyz;
		for (int axis = 0; axis < 3; axis++) {
			float move = VELOCITY[axis] * DELTA;
			if (move == 0.0) {
				continue;
			}
			vec3 candidate = next_position;
			candidate[axis] += move;
			// Test the particle's leading edge, not its center
			vec3 leading_edge = candidate;
			leading_edge[axis] += sign(move) * particle_radius;
			if (is_solid(leading_edge)) {
				float hit_speed = abs(VELOCITY[axis]);
				VELOCITY[axis] = hit_speed > min_bounce_speed ? -VELOCITY[axis] * bounce : 0.0;
			} else {
				next_position = candidate;
			}
		}
	}
}
