/// The sea, seen through the window of a boat that sinks very slowly. Red light goes first, as it does in real water.
let waterShader = """
struct U { float2 size; float time, depth, light, fish; };
float hash(float2 p) { p = fract(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float noise(float2 p) { float2 i = floor(p), f = fract(p); f = f * f * (3 - 2 * f); return mix(mix(hash(i), hash(i + float2(1, 0)), f.x), mix(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y); }
float fbm(float2 p) { float v = 0, a = .5; for (int i = 0; i < 5; i++) { v += a * noise(p); p = p * 2.03 + 17.1; a *= .5; } return v; }
float caustic(float2 p, float t) { float v = 0; for (int i = 0; i < 2; i++) { float2 q = p * (1 + i * .7) + float2(t * .12, -t * .09) * (i > 0 ? -1 : 1); q += .6 * float2(noise(q * 1.3 + t * .11), noise(q * 1.3 + 9 - t * .1)); v += pow(1 - abs(noise(q * 2.2) * 2 - 1), 7); } return v; }
fragment float4 paint(float4 pos [[position]], constant U& u [[buffer(0)]]) {
    float2 uv = pos.xy / u.size; float wide = u.size.x / u.size.y, t = u.time;
    float2 p = float2((uv.x - .5) * wide, uv.y);
    float k = 1 - exp(-u.depth / 15), L = u.light;
    float3 top = mix(float3(.50, .88, .86), float3(.02, .23, .45), k), low = mix(float3(.02, .42, .56), float3(.004, .030, .085), k);
    float3 col = mix(top, low, pow(uv.y, .7)) * mix(.42, 1, L);
    float sun = .16 * wide;
    // The surface from below: a bright window that ripples, while it is near.
    float near = exp(-u.depth / 9);
    float2 s = float2(p.x / (uv.y + .16), 1 / (uv.y + .16));
    col += float3(.85, 1, .95) * caustic(s * 1.1, t) * smoothstep(.34, 0., uv.y) * near * .65 * L;
    col += float3(.80, 1, .92) * exp(-length((p - float2(sun, -.1)) * float2(.75, 1.25)) * mix(3, 2.4, k)) * mix(.75, .22, k) * L;
    // Rays from the sun, slowly changing.
    float2 d = p - float2(sun, -.45); float a = atan2(d.x, d.y);
    float ray = noise(float2(a * 11 + t * .05, t * .06)) * .65 + noise(float2(a * 27 - t * .06, t * .08 + 5)) * .35;
    col += float3(.62, .95, .86) * smoothstep(.45, .95, ray) * exp(-uv.y * mix(1.5, 3, k)) * mix(.42, .16, k) * L;
    // A school of fish, between the far reef and the near one.
    float school = 0;
    // Rock, from far to near. Far rock is almost the colour of the water.
    for (int i = 0; i < 3; i++) {
        float f = i / 2., x = p.x + i * 7.3;
        float side = pow(abs(p.x + (i == 1 ? .5 : -.35)) / max(wide, 1.3) * 1.7, 2.);
        float h = .03 + .04 * f + side * (.13 + .10 * f) + fbm(float2(x * (1.6 + i), i * 3.1)) * .17 + (fbm(float2(x * 11, uv.y * 7 + i)) - .5) * .05;
        float edge = 1 - h, m = smoothstep(edge - .003, edge + .003, uv.y);
        float3 water = mix(top, low, pow(edge, .7)) * mix(.42, 1, L);
        float3 rock = mix(water * .80, low * .22 * mix(.42, 1, L), f);
        float lit = exp(-(uv.y - edge) * 26);
        rock += water * lit * .32 * (1 - .4 * f);
        rock += float3(.6, 1, .85) * caustic(float2(p.x * 3, uv.y * 7) + i * 4, t) * near * L * .10 * (.35 + .4 * f) * (.4 + lit * 2);
        rock *= .82 + .36 * fbm(float2(p.x, uv.y) * (13 + 9 * i));
        col = mix(col, rock, m);
        if (i == 1 && u.fish > .5) {
            float2 c = float2(sin(t * .021) * wide * .42, .47 + .07 * sin(t * .05)); float dir = cos(t * .021) > 0 ? 1 : -1;
            if (abs(p.x - c.x) < .36 && abs(p.y - c.y) < .14) for (int n = 0; n < 34; n++) {
                float2 r = float2(hash(float2(n, 1.7)), hash(float2(n, 8.3))) - .5;
                float2 q = p - c - r * float2(.62, .20) - .008 * float2(sin(t * .7 + n), cos(t * .9 + n * 2)); q.x *= dir;
                float z = .0075 + .0055 * hash(float2(n, 3.1)); q.y += sin(q.x / z * .9 - t * 6 + n) * z * .10;
                float body = length(q / float2(z * 1.9, z * .62)) - 1, tail = max(abs(q.y) - (-q.x - z * 1.5) * .75, max(-q.x - z * 2.7, q.x + z * 1.5)) / z;
                school = max(school, max(smoothstep(.12, -.12, body), smoothstep(.12, -.12, tail)));
            }
            col = mix(col, mix(low * .55, top, .10) * mix(.4, 1, L), school * .82);
        }
    }
    // Specks that drift, and at night a few that glow.
    for (int i = 0; i < 3; i++) {
        float g = 9 + i * 8; float2 q = p * g + float2(t * .05 * (i + 1), -t * .035 * (i + 1)), c = floor(q); float r = hash(c + i * 31);
        float2 o = float2(hash(c + 3.3), hash(c + 7.7)) * .7 + .15; float dot = smoothstep(.055, 0., length(fract(q) - o)) * step(.62, r);
        col += mix(float3(.5, .75, .75) * .16 * (.25 + L), float3(.25, 1, .85) * .9 * (.5 + .5 * sin(t * .8 + r * 60)), step(.90, r) * smoothstep(.4, .12, L)) * dot;
    }
    // Bubbles from below, now and then.
    for (int n = 0; n < 9; n++) {
        float r = hash(float2(n, 5.5)), y = 1.1 - fract(t * (.022 + .01 * r) + r * 7) * 1.3; float2 q = p - float2((r - .5) * .16 - wide * .27 + .012 * sin(y * 30 + n), y);
        float z = .003 + .005 * r * (1.2 - y), e = length(q);
        col += float3(.7, .95, .95) * (smoothstep(z, z * .8, e) * .10 + smoothstep(z * .25, 0., abs(e - z * .85)) * .35) * (.25 + .75 * L);
    }
    float2 v = uv - .5; col *= 1 - dot(v, v) * .55;
    return float4(saturate(col + (hash(pos.xy) - .5) / 200), 1); // a little grain hides the steps in smooth colours
}
"""
