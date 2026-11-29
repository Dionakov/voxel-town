shader_type spatial;

uniform sampler2DArray block_textures : source_color, filter_nearest_mipmap;
uniform float face_shading_ratio_top = 1.0;
uniform float face_shading_ratio_left_right = 0.8;
uniform float face_shading_ratio_front_back = 0.6;
uniform float face_shading_ratio_bottom = 0.5;

varying flat int texture_layer;

varying vec3 world_space_normal;
void vertex() {
	texture_layer = int(UV2.x);
	world_space_normal = NORMAL;
}

void fragment() {
	ALBEDO = texture(block_textures, vec3(UV, float(texture_layer))).rgb;

	if (world_space_normal.y == 1.0) {
		ALBEDO *= face_shading_ratio_top;
	} else if (world_space_normal.y == -1.0) {
		ALBEDO *= face_shading_ratio_bottom;	
	} else if (world_space_normal.x != 0.0) {
		ALBEDO *= face_shading_ratio_left_right;	
	} else if (world_space_normal.z != 0.0) {
		ALBEDO *= face_shading_ratio_front_back;	
	}

}