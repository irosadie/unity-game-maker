#ifndef EXAMPLE_MOTOR_FINISH
#define EXAMPLE_MOTOR_FINISH

float MotorStripe(float phase, float width)
{
    float distance = abs(frac(phase) - .5);
    float aa = max(fwidth(phase), .012);
    return (1 - smoothstep(max(0, width - aa), width + aa, distance)) * saturate(1 - aa * 2);
}

void MotorFinish(float3 p, float3 detail, inout half3 albedo, inout half smoothness, out float relief)
{
    relief = 0;
    if (detail.x < .5) return;

    if (detail.x < 1.5)
    {
        float across = abs(p.x) / detail.y;
        float revolution = atan2(p.z, p.y) * .15915494;
        float stagger = p.x > 0 ? .38 : 0;
        float depth = max(0, detail.z - length(p.yz));
        float chevron = MotorStripe(revolution * 34 + across * 1.55 + stagger, .15);
        float crown = smoothstep(.06, .17, across) * (1 - smoothstep(.011, .023, depth));
        float center = (1 - smoothstep(.025, .075, across)) * MotorStripe(revolution * 18, .30);
        float grooves = max(chevron * crown, center);
        float sidewall = smoothstep(.77, .93, across);
        float bands = MotorStripe(depth * 92, .10) * smoothstep(.011, .025, depth) * (1 - smoothstep(.042, .050, depth)) * sidewall;
        albedo *= 1 - grooves * .68 + bands * .30;
        smoothness = lerp(smoothness, .09, grooves);
        relief = -.00115 * grooves + .00036 * bands;
    }
    else if (detail.x < 2.5)
    {
        float grain = ExampleNoise(p.xz * 730);
        float edge = 1 - smoothstep(.014, .056, abs(abs(p.x) / detail.y - .86));
        float stitch = edge * MotorStripe(p.z * 79, .21);
        albedo *= .86 + grain * .28 + stitch * .36;
        smoothness *= .82 + grain * .28;
        relief = grain * .00016 + stitch * .00024;
    }
    else if (detail.x < 3.5)
    {
        float brush = ExampleNoise(float2(p.y * 610, p.z * 44));
        albedo *= .89 + brush * .20;
        smoothness *= .89 + brush * .16;
    }
    else if (detail.x < 4.5)
    {
        float r = length(p.yz);
        float revolution = atan2(p.z, p.y) * .15915494;
        float ratio = r / detail.y;
        float outer = abs(frac(revolution * 18) - .5) * .032;
        float inner = abs(frac(revolution * 18 + .5) - .5) * .032;
        float outerDrill = length(float2(outer, r - detail.y * .87));
        float innerDrill = length(float2(inner, r - detail.y * .73));
        float drill = min(outerDrill, innerDrill);
        float aa = max(fwidth(drill), .0003);
        float hole = (1 - smoothstep(.0028 - aa, .0028 + aa, drill)) * (1 - saturate(aa * 260));
        float scoring = MotorStripe(r * 420, .15) * smoothstep(.58, .76, ratio);
        albedo *= 1 - hole * .86 - scoring * .17;
        smoothness *= 1 - hole * .69 - scoring * .18;
        relief = -.00055 * hole;
    }
    else
    {
        float prism = MotorStripe(p.x * 144 + p.y * 24, .19);
        albedo *= .86 + .19 * prism;
        smoothness *= .83 + prism * .17;
        relief = .00028 * prism;
    }
}

half3 MotorReliefNormal(float3 world, half3 normal, float relief)
{
    float3 dx = ddx(world), dy = ddy(world);
    float3 across = cross(dy, normal), along = cross(normal, dx);
    float determinant = dot(dx, across);
    float3 gradient = ddx(relief) * across + ddy(relief) * along;
    return normalize(normal - gradient * sign(determinant) / max(abs(determinant), 1e-9));
}

#endif
