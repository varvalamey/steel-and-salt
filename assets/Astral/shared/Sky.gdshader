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
    vec3 ray = normalize(world_pos - CAMERA_POSITION_WORLD);
    float h = ray.y;
    float longitude = atan(ray.x, -ray.z) / 6.2831853;
    vec2 uv = vec2(longitude * 3.0, h * 0.94 + 0.42);
    float t = TIME * speed;
    float broad = texture(vapour, uv + vec2(t*0.001, 0.0)).r;
    float fine = texture(vapour, uv*2.0 + vec2(t*0.0015, 0.0)).g;
    float puffs = smoothstep(0.45,0.70,broad*0.72+fine*0.28);
    float rise = smoothstep(0.005,0.41,h);
    vec3 air = mix(horizon.rgb, zenith.rgb, 0.10 + rise*0.90);
    float wisps = (0.17+clouds)*puffs*(1.0-smoothstep(0.22,0.52,h));
    air = mix(air, vec3(1.0), min(wisps,0.94));
    float low = 1.0-smoothstep(-0.035,0.046,h + (fine-.5)*.021);
    ALBEDO = mix(air, zenith.rgb, low);
}
