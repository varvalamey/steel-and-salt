shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled;

uniform sampler2D branches : source_color, filter_linear_mipmap, repeat_disable;
uniform vec4 tint : source_color = vec4(0.65, 0.87, 1.0, 1.0);
uniform float emission;
uniform float opacity;
uniform float pulse_speed;
uniform float pulse_amount;
uniform float response = 1.0;
uniform float fade_distance;

void fragment() {
    vec4 ice = texture(branches, UV);
    // A broad, soft fringe follows the same fern texture, without a second quad.
    float soft = textureLod(branches, UV, 4.1).a;
    float rim = 1.0 - smoothstep(0.32, 0.5, max(abs(UV.x - 0.5), abs(UV.y - 0.5)));
    float fade = 1.0 - smoothstep(fade_distance * 0.78, fade_distance, length(VERTEX));
    float glow = response * emission * (1.0 + pulse_amount * sin(TIME * pulse_speed));
    ALBEDO = mix(ice.rgb, tint.rgb, 0.4);
    ROUGHNESS = 0.65;
    EMISSION = tint.rgb * glow * (0.46 + 0.34 * ice.a);
    ALPHA = clamp(ice.a + soft * min(glow, 1.0) * 0.9, 0.0, 1.0) * rim * opacity * fade;
}
