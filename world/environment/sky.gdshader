shader_type sky;

// Global, because changing a uniform of the material makes the engine compute the light of the sky again.
global uniform vec3 sun_direction;
global uniform mat3 sky_rotation;

uniform vec3 star_color : source_color = vec3(1.0);
uniform float min_star_strength = 0.3;

uniform vec3 sun_color : source_color = vec3(1.0);
uniform vec3 sun_color_horizon : source_color = vec3(1.0);
uniform vec3 sunset_color : source_color = vec3(1.0);
uniform float sun_inner_radius = 1.5;
uniform float sun_outer_radius = 2.0;
uniform float sun_glow_strength = 2.39;

uniform vec3 moon_color : source_color = vec3(1.0);
uniform float moon_inner_radius = 1.5;
uniform float moon_outer_radius = 2.0;
uniform float moon_glow_strength = 1.2;

uniform vec3 zenith_color : source_color = vec3(0.2, 0.4, 0.9);
uniform vec3 horizon_color : source_color = vec3(0.2, 0.4, 0.9);

uniform vec3 ground_bottom_color : source_color = vec3(0.1, 0.3, 0.8);
uniform vec3 ground_horizon_color : source_color = vec3(0.1, 0.3, 0.8);

uniform float star_density = 500.0;
uniform float star_threshold = 0.995;
uniform float star_size = 0.1; // star radius in degrees; keep radians(star_size) * star_density < 0.5

uniform float radiance_cubemap_adjust_ratio = 1.3;

float hash13(vec3 p) {
	p = fract(p * 0.1031);
	p += dot(p, p.zyx + 31.32);
	return fract((p.x + p.y) * p.z);
}

void sky() {
	vec3 moon_direction = -sun_direction;
	if (EYEDIR.y < 0.0) {
		float ground_ratio = pow(-EYEDIR.y, 0.3);
		COLOR = mix(ground_horizon_color, ground_bottom_color, ground_ratio);
	} else {
		float sky_ratio = pow(EYEDIR.y, 0.3);	
		COLOR = mix(horizon_color, zenith_color, sky_ratio);
	}

	float low_sun_mask = smoothstep(-0.1, 0.0, sun_direction.y) * (1.0 - smoothstep(0.2, 0.3, sun_direction.y));
	float toward_sun_mask = (dot(EYEDIR, sun_direction) + 1.0) / 2.0;
	float near_horizon_mask = smoothstep(0.2, 0.0, abs(EYEDIR.y));
	float sunset_mask = toward_sun_mask * near_horizon_mask * low_sun_mask;
	COLOR += sunset_color * sunset_mask;

	if (!AT_CUBEMAP_PASS) {
		// The cell only picks WHERE a star goes; the star itself is a round dot of
		// fixed angular size, so every star looks the same whatever the cube/sphere slice.
		if (EYEDIR.y > 0.0) {
			vec3 p = inverse(sky_rotation) * EYEDIR * star_density; // point on a sphere of radius star_density
			vec3 cell = floor(p);
			vec3 center = cell + 0.5;
			vec3 star_pos = normalize(center) * star_density;       // cell centre pushed onto the sphere
			float r = radians(star_size) * star_density;             // star radius, in cell units
			vec3 off = abs(star_pos - center);
			bool fits = max(off.x, max(off.y, off.z)) + r < 0.5;     // dot lies fully inside its cell
			float cell_hash = hash13(cell);
			if (fits && cell_hash < star_threshold) {
				float dot_mask = 1.0 - smoothstep(r * 0.5, r, distance(p, star_pos)); // soft edge against aliasing
				float star_strength = max(min_star_strength, cell_hash / star_threshold);
				float night_mask = smoothstep(0.1, 0.4, moon_direction.y);
				COLOR += star_color * night_mask * star_strength * dot_mask;
			}
		} 

		float eye_sun_angle_cos = dot(EYEDIR, sun_direction);
		float outer_radius = max(sun_outer_radius, sun_inner_radius);
		float sun_disk = smoothstep(cos(radians(outer_radius)), cos(radians(sun_inner_radius)), eye_sun_angle_cos);
		float sun_glow = pow(max(eye_sun_angle_cos, 0.0), 700.0);
		float sun_color_ratio = smoothstep(-0.3, -0.1, sun_direction.y) * (1.0 - smoothstep(0.03, 0.2, sun_direction.y));
		vec3 sun_color_final = mix(sun_color, sun_color_horizon, sun_color_ratio);
		COLOR += sun_color_final * sun_glow * sun_glow_strength;
		COLOR = mix(COLOR, sun_color_final, sun_disk);

		float eye_moon_angle_cos = dot(EYEDIR, moon_direction);
		outer_radius = max(moon_outer_radius, moon_inner_radius);
		float moon_disk = smoothstep(cos(radians(outer_radius)), cos(radians(moon_inner_radius)), eye_moon_angle_cos);
		float moon_glow = pow(max(eye_moon_angle_cos, 0.0), 1000.0);
		COLOR += moon_color * moon_glow * moon_glow_strength;
		COLOR = mix(COLOR, moon_color, moon_disk);
	} else {
		COLOR = mix(COLOR, vec3(1.0), radiance_cubemap_adjust_ratio);
	}
}
