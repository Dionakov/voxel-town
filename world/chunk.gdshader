shader_type spatial;

uniform sampler2DArray block_textures : source_color, filter_nearest_mipmap;

varying flat int texture_layer;
void vertex() {
	texture_layer = int(UV2.x);
}

void fragment() {
	ALBEDO = texture(block_textures, vec3(UV, float(texture_layer))).rgb;
}