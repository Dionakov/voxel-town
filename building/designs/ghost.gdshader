shader_type spatial;
// depth_prepass_alpha: only the nearest faces show, not every wall behind them.
render_mode unshaded, blend_mix, depth_prepass_alpha, shadows_disabled;

uniform sampler2DArray block_textures : source_color, filter_nearest_mipmap, repeat_enable;
instance uniform vec4 tint : source_color = vec4(0.45, 0.8, 1.0, 0.75);

// The same value as GlowFlag in BlockRegistry.cs.
const int GLOW_FLAG = 1024;
varying flat int texture_layer;
varying flat float shade;

void vertex() {
	texture_layer = int(UV2.x) % GLOW_FLAG;
	shade = NORMAL.y > 0.5 ? 1.0 : (abs(NORMAL.x) > 0.5 ? 0.85 : 0.7);
	// Draws it a little closer to the camera, to stay in front of the ground that it will replace.
	Z_CLIP_SCALE = 0.998;
}

void fragment() {
	vec4 texture_color = texture(block_textures, vec3(UV, float(texture_layer)));
	if (texture_color.a < 0.5) {
		discard;
	}
	ALBEDO = mix(texture_color.rgb, tint.rgb, 0.45) * shade;
	ALPHA = tint.a;
}
