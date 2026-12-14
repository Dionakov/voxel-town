shader_type spatial;
render_mode unshaded, cull_back;

uniform vec3 albedo : source_color = vec3(0.3);
uniform float progress : hint_range(0.0, 1.0);
uniform sampler2D crack_edges;  // NoiseTexture2D, cellular, distance-2-sub
uniform sampler2D crack_order;  // NoiseTexture2D, simplex

uniform float shake_start = 0.9;      // final 10%
uniform float shake_amount = 0.003;   // 3 mm (1 unit = 1 m)
uniform float shake_rate = 30.0;      // new offset this many times per second

// Generates a pseudo random value between 0.0 and 1.0
float random(vec2 uv) {
    return fract(sin(dot(uv.xy,
        vec2(12.9898,78.233))) * 43758.5453123);
}


void vertex() {
	if (progress > shake_start) {
		float t = floor(TIME * shake_rate);
		vec3 offset = vec3(
			random(vec2(t, 1.0)),
			random(vec2(t, 2.0)),
			random(vec2(t, 3.0))
		) * 2.0 - 1.0;
		VERTEX *= 1.0 + 2.0 * shake_amount;
		VERTEX += offset * shake_amount;
	}
}

void fragment() {
	float edges_noise = texture(crack_edges, UV).r;
	float order_noise = texture(crack_order, UV).r;
	
	float edge = smoothstep(0.97, 0.99, 1.0 - edges_noise);
	float order = 1.0 - step(progress, order_noise);
	ALBEDO = albedo;
	ALPHA = edge * order;
	//ALBEDO = vec3(edges_noise);
}
