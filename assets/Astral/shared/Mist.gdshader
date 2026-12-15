shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, depth_draw_never, blend_mix;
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

uniform float layer = 0.0;
void fragment() {
    float t = TIME*speed;
    vec2 p = world_pos.xz;
    vec2 uv = p*vec2(.049,.110)+vec2(.23,.41)*layer;
    float a = texture(vapour,uv-vec2(.014*t,.002*t)).r;
    float b = texture(vapour,uv*1.73+vec2(.006*t,.002*t)).g;
    float c = texture(vapour,uv*3.0-vec2(.012*t,0.0)).b;
    float haze = smoothstep(.28+.035*layer,.71,a*.56+b*.32+c*.12);
    float fade = 1.0-smoothstep(8.0,26.0,length(p-CAMERA_POSITION_WORLD.xz));
    ALBEDO = mix(zenith.rgb, vec3(1.0),.78);
    ALPHA = haze*density*(.77-.14*layer)*fade;
}
