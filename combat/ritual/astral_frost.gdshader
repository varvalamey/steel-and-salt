shader_type spatial;
render_mode unshaded, cull_disabled;

uniform sampler2D vapour : repeat_enable, filter_linear_mipmap;
varying vec2 world_xz;
varying float height;
varying float face;

void vertex() {
    world_xz = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
    // The unsubdivided boxes have only top and bottom vertices.
    height = step(0.0, VERTEX.y);
    face = abs(NORMAL.y);
}

void fragment() {
    vec2 uv = vec2(dot(world_xz, vec2(0.37, 0.31)), height * 0.38);
    float grain = texture(vapour, uv).r;
    float frost = texture(vapour, uv * vec2(3.1, 1.6) + vec2(0.0, TIME * 0.012)).g;
    float edge = 0.55 * grain + 0.45 * frost;

    if (face > 0.5 || height > 0.34 + edge * 0.65) {
        discard;
    }
    vec3 base = mix(vec3(0.055, 0.14, 0.23), vec3(0.38, 0.56, 0.68), edge);
    ALBEDO = mix(base, vec3(0.79, 0.88, 0.94), smoothstep(0.18, 0.9, height + 0.24 * frost));
}
