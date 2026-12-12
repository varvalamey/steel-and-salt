shader_type canvas_item;

uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_linear;
uniform float distortion : hint_range(0.0, 0.1) = 0.035;
uniform float vignette : hint_range(0.0, 1.0) = 0.7;
uniform float pull : hint_range(0.0, 1.0) = 0.0;
uniform float blackout : hint_range(0.0, 1.0) = 0.0;

void fragment() {
	vec2 offset = SCREEN_UV - vec2(0.5);
	float radius = length(offset * vec2(1.0, 0.85));
	vec2 sample_uv = SCREEN_UV + offset * distortion * pull * (1.0 + 5.0 * radius * radius);
	vec3 scene = texture(screen_texture, sample_uv).rgb;
	float edges = smoothstep(0.18, 0.65, radius);
	COLOR = vec4(scene * (1.0 - edges * vignette * pull) * (1.0 - blackout), 1.0);
}
