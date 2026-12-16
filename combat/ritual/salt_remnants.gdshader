shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;

float hash(vec2 cell) {
	return fract(sin(dot(cell, vec2(127.1, 311.7))) * 43758.54);
}

void fragment() {
	vec2 offset = UV - 0.5;
	float angle = atan(offset.y, offset.x);
	float radius = length(offset);
	float broken = smoothstep(0.12, 0.42, sin(angle * 4.0 + 1.9) * 0.33 + cos(angle * 9.0) * 0.19 + 0.39);
	float granules = hash(floor(UV * 275.0));
	float line = 1.0 - smoothstep(0.006, 0.023, abs(radius - (0.413 + sin(angle * 13.0) * 0.003)));
	float scatter = (1.0 - smoothstep(0.014, 0.057, abs(radius - 0.413))) * step(0.965, granules);
	ALBEDO = mix(vec3(0.33, 0.36, 0.40), vec3(0.73, 0.74, 0.71), granules);
	ALPHA = (line * smoothstep(0.17, 0.75, granules) * broken * 0.85 + scatter * 0.25) * 0.9;
}
