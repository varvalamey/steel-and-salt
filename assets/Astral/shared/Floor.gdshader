shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;
uniform sampler2D vapour : repeat_enable, filter_linear_mipmap;
uniform vec4 horizon : source_color;
uniform vec4 zenith : source_color;
uniform vec4 shadow_tint : source_color;
uniform float clouds : hint_range(0.0,1.0);
uniform float density : hint_range(0.0,1.0);
uniform float speed : hint_range(0.0,3.0);
varying vec3 world_pos;
void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    vec2 p = world_pos.xz;
    float t = TIME*speed;
    vec2 uv = p*vec2(0.060,0.105);
    float a = texture(vapour,uv+vec2(.008*t,.003*t)).r;
    float b = texture(vapour,uv*2.2-vec2(.006*t,0.0)).g;
    float c = texture(vapour,uv*5.1).b;
    float veil = smoothstep(.16,.81,a*.56+b*.32+c*.12);
    vec3 ground = mix(shadow_tint.rgb,zenith.rgb,.25+.75*veil);
    float fade = smoothstep(4.0,24.0,length(p-CAMERA_POSITION_WORLD.xz));
    ALBEDO = mix(ground,zenith.rgb,fade);
}
