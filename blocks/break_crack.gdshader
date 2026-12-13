shader_type spatial;
render_mode unshaded, cull_back;

uniform vec3 albedo : source_color = vec3(0.3);
uniform float progress : hint_range(0.0, 1.0);
uniform sampler2D crack_edges;  // NoiseTexture2D, cellular, distance-2-sub
uniform sampler2D crack_order;  // NoiseTexture2D, simplex

void fragment() {
	float edges_noise = texture(crack_edges, UV).r;
	float order_noise = texture(crack_order, UV).r;
	
	float edge = smoothstep(0.97, 0.99, 1.0 - edges_noise);
	float order = 1.0 - step(progress, order_noise);
	//ALBEDO = vec3(order_noise);
	ALBEDO = albedo;
	ALPHA = edge * order;
}
