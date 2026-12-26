shader_type spatial;
render_mode unshaded, blend_mix, skip_vertex_transform;

void vertex() {
	VERTEX = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	VERTEX *= 0.995;
}

void fragment() {
	ALBEDO = vec3(1);
	ALPHA = 0.5;
}
