shader_type particles;

uniform float pull = 0.0;
uniform float spin = 2.4;
uniform float seed_shift = 0.0;
uniform float particle_size = 1.0;

float random_value(float n) {
	return fract(sin(n * 41.73) * 43758.54);
}

void process() {
	float id = float(INDEX) + seed_shift;
	float age = fract(TIME * mix(0.34, 0.60, random_value(id + 19.0)) + random_value(id + 7.0));
	float angle = random_value(id) * TAU + TIME * spin + age * 1.5;
	float radius = mix(0.72, 1.10, random_value(id + 2.0)) * mix(1.0, 0.16, pull * age);
	float rise = age * mix(0.15, 1.5, pull);
	float size = particle_size * mix(0.65, 1.4, random_value(id + 5.0));
	TRANSFORM = mat4(vec4(size, 0.0, 0.0, 0.0), vec4(0.0, size, 0.0, 0.0),
		vec4(0.0, 0.0, size, 0.0), vec4(cos(angle) * radius, 0.04 + rise, sin(angle) * radius, 1.0));
	COLOR = vec4(1.0, 1.0, 1.0, smoothstep(0.0, 0.16, age) * (1.0 - smoothstep(0.72, 1.0, age)));
}
