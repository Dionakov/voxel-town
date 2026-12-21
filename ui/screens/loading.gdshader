shader_type canvas_item;

uniform float appear_progress : hint_range(0.0, 1.0, 0.002) = 0.0;
uniform float density : hint_range(1.0, 500.0, 5.0) = 300.0;

float random(vec2 uv) {
    return fract(sin(dot(uv.xy,
        vec2(12.9898,78.233))) * 43758.5453123);
}

void fragment() {
	vec2 uv = UV;
	vec2 cell = floor(uv * density);
	float limit = max(0.001, random(cell));
	float epsilon = 1.0 / density;
	COLOR.a = smoothstep(max(0, limit - epsilon), min(1.0, limit + epsilon), 1.0 - appear_progress);
}