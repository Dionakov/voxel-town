shader_type spatial;
render_mode cull_disabled;

// Like TIME, but stops while the game is paused.
global uniform float world_seconds;

// Clamped: at the top edge, UV.y can land a hair below 0 and wrap to the tile's opaque bottom
// row, which drew a line above every plant.
uniform sampler2DArray block_textures : source_color, filter_nearest, repeat_disable;
// Gusts: a noise scrolled across the world along wind_direction. Sampled in vertex(), so it
// needs no mipmaps.
uniform sampler2D wind_noise : repeat_enable, filter_linear;

uniform vec2 wind_direction = vec2(1.0, 0.3);
// Blocks per second the gusts travel.
uniform float wind_speed = 2.0;
// Top sway, in blocks, at full gust.
uniform float wind_strength = 0.25;
// Blocks: the size of a gust on the ground (one noise texture covers this many blocks).
uniform float gust_scale = 24.0;
// The always-on sway between gusts, 0..1 of wind_strength.
uniform float calm_sway = 0.25;
uniform float flutter_strength = 0.04;
uniform float flutter_speed = 6.0;
// Base of the plant, before light: a cheap stand-in for AO.
uniform float base_darkness = 0.55;
// Blocks from the camera: plants shrink into the ground between the two. Keep fade_end at
// Chunk.PLANT_DRAW_DISTANCE minus a chunk, where the chunk stops drawing them.
uniform float fade_start = 28.0;
uniform float fade_end = 40.0;
const float MAX_PLANT_HEIGHT = 1.0;

varying flat int texture_layer;

void vertex() {
	texture_layer = int(UV2.x);
	float phase = UV2.y * TAU;
	// UV.y is 0 at the top and 1 at the base: the roots stay put, the tips move most.
	// Squared, so blades bend instead of shearing.
	float sway_weight = (1.0 - UV.y) * (1.0 - UV.y);

	vec3 world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec2 direction = normalize(wind_direction);
	vec2 gust_uv = (world_position.xz - direction * wind_speed * world_seconds) / gust_scale;
	float gust = textureLod(wind_noise, gust_uv, 0.0).r;
	float sway = mix(calm_sway, 1.0, gust) * (0.85 + 0.15 * sin(world_seconds * 1.7 + phase));
	vec2 bend = direction * sway * wind_strength;
	bend += vec2(sin(world_seconds * flutter_speed + phase), cos(world_seconds * flutter_speed * 1.3 + phase)) * flutter_strength;

	VERTEX.xz += bend * sway_weight;
	// Bent tips get shorter, so a blade doesn't stretch.
	VERTEX.y -= dot(bend, bend) * 0.5 * sway_weight;

	// Sinks the tips below the grass block's top face, which hides them.
	float shrink = smoothstep(fade_start, fade_end, distance(world_position.xz, CAMERA_POSITION_WORLD.xz));
	VERTEX.y -= (1.0 - UV.y) * MAX_PLANT_HEIGHT * shrink;
}

void fragment() {
	vec4 texture_color = texture(block_textures, vec3(UV, float(texture_layer)));
	ALBEDO = texture_color.rgb * mix(1.0, base_darkness, UV.y * UV.y);
	ALPHA = texture_color.a;
	ALPHA_SCISSOR_THRESHOLD = 0.5;
	// Back faces would get the flipped normal (pointing down, dark): force up on both sides.
	NORMAL = (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz;
}
