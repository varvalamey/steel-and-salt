shader_type spatial;

float hash(vec2 cell) {
	return fract(sin(dot(cell, vec2(127.1, 311.7))) * 43758.54);
}

float noise_at(vec2 point) {
	vec2 cell = floor(point);
	vec2 blend = smoothstep(vec2(0.0), vec2(1.0), fract(point));
	return mix(mix(hash(cell), hash(cell + vec2(1, 0)), blend.x),
		mix(hash(cell + vec2(0, 1)), hash(cell + vec2(1, 1)), blend.x), blend.y);
}

void fragment() {
	vec2 grid = UV * vec2(12.0, 15.0) + vec2(noise_at(UV * 30.0) - 0.5) * 0.045;
	grid.x += 0.5 * mod(floor(grid.y), 2.0);
	vec2 local = fract(grid);
	float seams = smoothstep(0.006, 0.026, min(min(local.x, 1.0 - local.x), min(local.y, 1.0 - local.y)));
	float mineral = noise_at(UV * 26.0) * 0.56 + noise_at(UV * 130.0) * 0.24 + hash(floor(grid)) * 0.2;
	ALBEDO = mix(vec3(0.061, 0.071, 0.085), mix(vec3(0.075, 0.086, 0.102), vec3(0.24, 0.26, 0.29), mineral), seams);
	ROUGHNESS = 0.91;
}
