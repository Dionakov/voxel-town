shader_type spatial;
render_mode unshaded, blend_mix, shadows_disabled;

uniform vec4 fill : source_color = vec4(0.25, 0.9, 1.0, 0.35);
uniform vec4 edge : source_color = vec4(0.85, 1.0, 1.0, 0.95);
uniform float edge_width = 0.05;
uniform float pulses_per_second = 0.6;

void vertex() {
	// Moves the surface slightly outwards, to stay in front of the real blocks.
	VERTEX += NORMAL * 0.01;
}

void fragment() {
	vec2 to_edge = min(UV, 1.0 - UV);
	float is_edge = step(min(to_edge.x, to_edge.y), edge_width);
	float pulse = 0.85 + 0.15 * sin(TIME * TAU * pulses_per_second);
	vec4 color = mix(fill, edge, is_edge);
	ALBEDO = color.rgb;
	ALPHA = color.a * pulse;
}
