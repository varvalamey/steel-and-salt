shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, fog_disabled;

uniform vec4 tint : source_color = vec4(0.30, 0.37, 0.48, 1.0);
uniform float density : hint_range(0.0, 2.0) = 1.0;
uniform float opacity : hint_range(0.0, 1.0) = 0.34;
uniform float speed : hint_range(0.0, 1.0) = 0.10;
uniform float layer_strength = 1.0;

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
	vec2 drift = vec2(TIME * speed, TIME * speed * 0.19);
	vec2 flow = UV * vec2(5.5, 2.5);
	float fog = noise_at(flow - drift) * 0.73 + noise_at(flow * 2.3 + drift * 1.4) * 0.27;
	vec2 edge = 1.0 - smoothstep(vec2(0.58, 0.25), vec2(1.0), abs(UV * 2.0 - 1.0));
	ALBEDO = tint.rgb;
	ALPHA = clamp(smoothstep(0.16, 0.86, fog) * edge.x * edge.y * density * opacity * layer_strength, 0.0, 0.78);
}
