shader_type spatial;

#include "res://blocks/trees/tree_shake.gdshaderinc"

// Repeat: blocks only use UVs 0..1, boulders go past 1.
uniform sampler2DArray block_textures : source_color, filter_nearest_mipmap, repeat_enable;
uniform float face_shading_ratio_top = 1.0;
uniform float face_shading_ratio_left_right = 0.8;
uniform float face_shading_ratio_front_back = 0.6;
uniform float face_shading_ratio_bottom = 0.5;
uniform float ao_light_affect = 0.3;
uniform bool ao_enabled = true;
// Debug: draws the AO alone, unlit (no texture, sun, shadows or face shading).
uniform bool show_ao_only = false;

uniform vec4 ao_curve = vec4(0.45, 0.65, 0.85, 1.0);   // brightness for levels 0..3
// Below 1 only for the held block: pulls it towards the camera so it draws in front of walls.
uniform float z_clip_scale = 1.0;

// Same numbers in BlockRegistry.cs.
const int GLOW_FLAG = 1024;
const int TREE_FLAG = 2048;
varying flat int texture_layer;
varying flat float glow;
// Interpolated on purpose: the gradient across the face is the whole point.
varying float ambient_occlusion_level; // 0..3
// flat: the 3 vertices of a triangle share it, so no interpolation error in the comparisons below.
varying flat vec3 world_space_normal;
varying flat float tint_variation;

float hash13(vec3 p) {
	p = fract(p * 0.1031);
	p += dot(p, p.zyx + 31.32);
	return fract((p.x + p.y) * p.z);
}

void vertex() {
	int layer_and_flags = int(UV2.x);
	texture_layer = layer_and_flags % GLOW_FLAG;
	glow = (layer_and_flags & GLOW_FLAG) != 0 ? 1.0 : 0.0;
	// Chunks never rotate, but boulders do.
	world_space_normal = normalize(mat3(MODEL_MATRIX) * NORMAL);
	ambient_occlusion_level = UV2.y;
	tint_variation = 1.0 - (hash13(VERTEX) / 15.0);
	Z_CLIP_SCALE = z_clip_scale;
	if ((layer_and_flags & TREE_FLAG) != 0) {
		VERTEX += get_tree_shake((MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz);
	}
}

// Maps an interpolated level (0..3) onto ao_curve, linearly between its 4 points.
float ao_brightness(float level) {
	// Interpolation isn't exact: a constant 3.0 can arrive as 3.0000002 (and 0.0 as -0.0000001).
	// Without the clamp, ceil() then indexes ao_curve[4]: undefined on the GPU (garbage, NaN).
	level = clamp(level, 0.0, 3.0);
	int lower = min(int(level), 2);
	return mix(ao_curve[lower], ao_curve[lower + 1], level - float(lower));
}

void fragment() {
	vec4 texture_color = texture(block_textures, vec3(UV, float(texture_layer)));
	ALBEDO = texture_color.rgb * tint_variation;
	ALPHA = texture_color.a;
	ALPHA_SCISSOR_THRESHOLD = 0.5;
	float ao = ao_brightness(ambient_occlusion_level);
	if (ao_enabled) {
		AO = ao;
		AO_LIGHT_AFFECT = ao_light_affect;
	}
	if (world_space_normal.y > 0.5) {
		ALBEDO *= face_shading_ratio_top;
	} else if (world_space_normal.y < -0.5) {
		ALBEDO *= face_shading_ratio_bottom;
	} else if (abs(world_space_normal.x) > 0.5) {
		ALBEDO *= face_shading_ratio_left_right;
	} else {
		ALBEDO *= face_shading_ratio_front_back;
	}
	EMISSION = texture_color.rgb * glow;
	if (show_ao_only) {
		// White under full sun clips to white with a linear tonemapper: show the value itself.
		ALBEDO = vec3(0.0);
		SPECULAR = 0.0;
		EMISSION = vec3(ao);
	}
}
