from pathlib import Path

root = Path(
    "Assets/_CEYLON/UI/MainMenu/Assets/Backgrounds/Shaders"
)

source = root / "CinematicMotion.shader"
destination = root / "CinematicAtmosphere.shader"

code = source.read_text()

def replace_once(old, new):
    global code

    if code.count(old) != 1:
        raise RuntimeError(
            f"Unexpected shader structure: {old}"
        )

    code = code.replace(old, new, 1)

replace_once(
    'Shader "CEYLON/Cinematic/AdvancedMotion"',
    'Shader "CEYLON/Cinematic/LivingAtmosphere"'
)

replace_once(
    '[Header(Animation Controls)]',
    '''
        [Header(Cloud Animation)]
        _CloudStrength ("Cloud Strength", Range(0,0.02)) = 0.003
        _CloudSpeed ("Cloud Speed", Range(0,2)) = 0.15

        [Header(Mountain Fog)]
        _FogStrength ("Fog Strength", Range(0,0.1)) = 0.025
        _FogSpeed ("Fog Speed", Range(0,2)) = 0.25

        [Header(Fortress Smoke)]
        _SmokeStrength ("Smoke Strength", Range(0,0.02)) = 0.004
        _SmokeSpeed ("Smoke Speed", Range(0,3)) = 0.6

        [Header(Dynamic Sunlight)]
        _SunlightStrength ("Sunlight Strength", Range(0,0.2)) = 0.035
        _SunlightSpeed ("Sunlight Speed", Range(0,2)) = 0.12

        [Header(Royal Cape)]
        _CapeStrength ("Cape Strength", Range(0,0.02)) = 0.004
        _CapeSpeed ("Cape Speed", Range(0,5)) = 1.4

        [Header(Atmospheric Controls)]
        _AtmosphereMask ("Atmosphere Mask", 2D) = "black" {}
        _EnableClouds ("Enable Clouds", Range(0,1)) = 1
        _EnableFog ("Enable Fog", Range(0,1)) = 1
        _EnableSmoke ("Enable Smoke", Range(0,1)) = 1
        _EnableSunlight ("Enable Sunlight", Range(0,1)) = 1
        _EnableCape ("Enable Cape", Range(0,1)) = 1

        [Header(Animation Controls)]
    '''
)

replace_once(
    'CBUFFER_START(UnityPerMaterial)',
    '''
            TEXTURE2D(_AtmosphereMask);
            SAMPLER(sampler_AtmosphereMask);

            CBUFFER_START(UnityPerMaterial)

            float _CloudStrength;
            float _CloudSpeed;

            float _FogStrength;
            float _FogSpeed;

            float _SmokeStrength;
            float _SmokeSpeed;

            float _SunlightStrength;
            float _SunlightSpeed;

            float _CapeStrength;
            float _CapeSpeed;

            float _EnableClouds;
            float _EnableFog;
            float _EnableSmoke;
            float _EnableSunlight;
            float _EnableCape;
    '''
)

replace_once(
    'distortion *= _AnimationEnabled;',
    '''
                float4 atmosphere = SAMPLE_TEXTURE2D(
                    _AtmosphereMask,
                    sampler_AtmosphereMask,
                    uv
                );

                float clouds =
                    atmosphere.r * _EnableClouds;

                float fog =
                    atmosphere.g * _EnableFog;

                float smoke =
                    atmosphere.b * _EnableSmoke;

                float cape =
                    atmosphere.a * _EnableCape;

                // Slow cloud drift.
                float cloudWave = sin(
                    time * _CloudSpeed + uv.y * 5.0
                );

                distortion.x +=
                    cloudWave *
                    _CloudStrength *
                    clouds;

                // Mountain mist movement.
                distortion.x +=
                    sin(uv.y * 30.0 + time * _FogSpeed) *
                    _FogStrength * 0.1 * fog;

                // Gentle smoke deformation.
                float smokeWave = sin(
                    uv.y * 95.0 - time * _SmokeSpeed
                );

                distortion.x +=
                    smokeWave *
                    _SmokeStrength *
                    smoke;

                distortion.y +=
                    sin(time * _SmokeSpeed + uv.x * 45.0) *
                    _SmokeStrength * 0.6 * smoke;

                // Royal cape fabric motion.
                float capeWave = sin(
                    uv.y * 65.0 + time * _CapeSpeed
                );

                distortion.x +=
                    capeWave *
                    _CapeStrength *
                    cape;

                distortion.y +=
                    cos(uv.y * 45.0 + time * _CapeSpeed) *
                    _CapeStrength * 0.3 * cape;

                distortion *= _AnimationEnabled;
    '''
)

replace_once(
    'return result;',
    '''
                // Subtle animated mountain mist.
                float fogPulse =
                    0.5 + 0.5 * sin(
                        uv.x * 25.0 +
                        time * _FogSpeed
                    );

                result.rgb = lerp(
                    result.rgb,
                    half3(0.76, 0.79, 0.78),
                    saturate(
                        fog * fogPulse *
                        _FogStrength *
                        _AnimationEnabled
                    )
                );

                // Soft sunlight around the existing sun.
                float2 sunPosition = float2(0.445, 0.785);

                float2 sunDelta = uv - sunPosition;
                sunDelta.x *= 1.7778;

                float sunGlow = exp(
                    -dot(sunDelta, sunDelta) * 35.0
                );

                float sunlightPulse =
                    0.5 + 0.5 * sin(
                        time * _SunlightSpeed
                    );

                result.rgb = saturate(
                    result.rgb +
                    half3(1.0, 0.72, 0.35) *
                    sunGlow *
                    sunlightPulse *
                    _SunlightStrength *
                    _EnableSunlight *
                    _AnimationEnabled
                );

                return result;
    '''
)

destination.write_text(code)

print(f"[SUCCESS] {destination}")
print("[CEYLON] Living Atmosphere Shader created.")
print("[CEYLON] Original Motion Shader preserved.")
