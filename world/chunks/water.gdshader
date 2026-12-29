shader_type spatial;
render_mode cull_disabled, depth_draw_opaque;

// Like TIME, but stops while the game is paused.
global uniform float world_seconds;

uniform sampler2DArray block_textures : source_color, filter_nearest_mipmap, repeat_enable;
uniform int texture_layer = 54;
uniform vec4 tint : source_color = vec4(0.08, 0.38, 0.68, 1.0);
uniform float tint_strength = 0.8;
// Looking straight down shows the bed; looking across, the surface hides it.
uniform float alpha_looking_down = 0.66;
uniform float alpha_looking_across = 0.92;
// Blocks per second the pattern drifts.
uniform vec2 drift = vec2(0.12, 0.05);

varying vec3 world_position;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 texture_color = texture(block_textures, vec3(world_position.xz * 0.5 + drift * world_seconds, float(texture_layer))).rgb;
	ALBEDO = mix(texture_color, tint.rgb, tint_strength);
	float facing = abs(dot(normalize(NORMAL), normalize(VIEW)));
	ALPHA = mix(alpha_looking_across, alpha_looking_down, facing);
	ROUGHNESS = 0.25;
	SPECULAR = 0.4;
}
