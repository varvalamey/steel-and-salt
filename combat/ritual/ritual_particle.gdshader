shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, fog_disabled;

uniform vec4 tint : source_color = vec4(0.08, 0.09, 0.13, 0.45);
varying float particle_alpha;

void vertex() {
	particle_alpha = COLOR.a;
	vec3 scale = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
	vec4 center = VIEW_MATRIX * MODEL_MATRIX[3];
	MODELVIEW_MATRIX = mat4(vec4(scale.x, 0.0, 0.0, 0.0), vec4(0.0, scale.y, 0.0, 0.0),
		vec4(0.0, 0.0, scale.z, 0.0), center);
}

void fragment() {
	vec2 offset = UV - 0.5;
	float cloud = 1.0 - smoothstep(0.08, 0.49, length(offset));
	float mist = 0.75 + 0.25 * sin(UV.x * 17.0 + sin(UV.y * 21.0) + TIME);
	ALBEDO = tint.rgb;
	ALPHA = cloud * mist * tint.a * particle_alpha;
}
