Shader "Custom/GrassShaderAdvanced"
{
    Properties
    {
        _Color ("Color", Color) = (0.2, 0.8, 0.2, 1)
        _TipColor ("Tip Color", Color) = (0.4, 1.0, 0.4, 1)
        _WindStrength ("Wind Strength", Float) = 0.5
        _WindSpeed ("Wind Speed", Float) = 2.0
        _BendAmount ("Bend Amount", Range(0, 1)) = 0.3
        
        // Rüzgar parametreleri
        _WindDirectionScale ("Wind Direction Scale", Float) = 0.05
        _WindStrengthScale ("Wind Strength Scale", Float) = 0.25
        _WindMaxLeanAngle ("Wind Max Lean Angle", Float) = 1.25
        _WindEasePower ("Wind Ease Power", Float) = 2.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float height : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float windIntensity : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 _Color;
            float4 _TipColor;
            float _WindStrength;
            float _WindSpeed;
            float _BendAmount;
            float _WindDirectionScale;
            float _WindStrengthScale;
            float _WindMaxLeanAngle;
            float _WindEasePower;

            #define PI 3.14159265359

            float random(float2 st)
            {
                return frac(sin(dot(st.xy, float2(12.9898, 78.233))) * 43758.5453123);
            }

            // Gelişmiş 2D noise (-1 ile 1 arası)
            float noise12(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                
                float a = random(i);
                float b = random(i + float2(1.0, 0.0));
                float c = random(i + float2(0.0, 1.0));
                float d = random(i + float2(1.0, 1.0));
                
                float noise01 = lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
                return noise01 * 2.0 - 1.0; // -1 ile 1 arası
            }

            // Çok katmanlı noise (FBM)
            float fbm(float2 p)
            {
                float value = 0.0;
                float amplitude = 0.5;
                float frequency = 1.0;
                
                for(int i = 0; i < 3; i++)
                {
                    value += amplitude * noise12(p * frequency);
                    frequency *= 2.0;
                    amplitude *= 0.5;
                }
                
                return value;
            }

            // Remap fonksiyonu
            float remap(float value, float inMin, float inMax, float outMin, float outMax)
            {
                return outMin + (value - inMin) * (outMax - outMin) / (inMax - inMin);
            }

            // EaseIn fonksiyonu
            float easeIn(float t, float power)
            {
                return pow(t, power);
            }

            float3x3 rotateX(float angle)
            {
                float c = cos(angle);
                float s = sin(angle);
                return float3x3(1, 0, 0, 0, c, -s, 0, s, c);
            }

            float3x3 rotateY(float angle)
            {
                float c = cos(angle);
                float s = sin(angle);
                return float3x3(c, 0, s, 0, 1, 0, -s, 0, c);
            }

            float3x3 rotateZ(float angle)
            {
                float c = cos(angle);
                float s = sin(angle);
                return float3x3(c, -s, 0, s, c, 0, 0, 0, 1);
            }

            v2f vert (appdata v, uint instanceID : SV_InstanceID)
            {
                v2f o;
                
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                
                // Instance ID'yi kullan
                float rand1 = random(float2(instanceID, 0));
                float rand2 = random(float2(instanceID, 1));
                float rand3 = random(float2(instanceID, 2));
                
                float randomLeanX = (rand1 * 2.0 - 1.0) * _BendAmount;
                float randomLeanZ = (rand2 * 2.0 - 1.0) * _BendAmount;
                float heightPercent = v.vertex.y;
                float heightCurve = heightPercent * heightPercent;
                
                float curveAmountX = randomLeanX * heightCurve;
                float curveAmountZ = randomLeanZ * heightCurve;
                
                float3x3 grassMatX = rotateX(curveAmountX);
                float3x3 grassMatZ = rotateZ(curveAmountZ);
                float3x3 combinedMat = mul(grassMatZ, grassMatX);
                
                float3 grassVertexPosition = mul(combinedMat, v.vertex.xyz);
                float4 worldPos = mul(unity_ObjectToWorld, float4(grassVertexPosition, 1.0));
                
                // === NOİSE TABANLI DİNAMİK RÜZGAR SİSTEMİ ===
                
                float time = _Time.y * _WindSpeed;
                float2 grassBladeWorldPos = worldPos.xz;
                
                // 1. RÜZGAR YÖNÜ (noise ile dinamik, 0-2π arası)
                float windDirNoise = noise12(grassBladeWorldPos * _WindDirectionScale + 0.05 * time);
                float windDir = remap(windDirNoise, -1.0, 1.0, 0.0, PI * 2.0);
                
                // 2. RÜZGAR GÜCÜNDEKİ DALGALANMA (ikinci noise katmanı)
                float windNoiseSample = noise12(grassBladeWorldPos * _WindStrengthScale + time);
                
                // 3. RÜZGAR EĞİLME AÇISI (0.25-1.0 arası remap, sonra ease)
                float windLeanAngle = remap(windNoiseSample, -1.0, 1.0, 0.25, 1.0);
                windLeanAngle = easeIn(windLeanAngle, _WindEasePower) * _WindMaxLeanAngle;
                
                // 4. ÇOK KATMANLI DETAY (daha karmaşık desenler için)
                float detailNoise = fbm(grassBladeWorldPos * 0.5 + time * 0.5);
                float detailWind = detailNoise * 0.3;
                
                // 5. ANI RÜZGAR PATLMALARI (Gusts)
                float gustNoise = noise12(grassBladeWorldPos * 0.1 + time * 1.5);
                float gust = pow(max(0, gustNoise), 4.0) * 0.5;
                
                // Toplam rüzgar gücü
                float totalWindStrength = (windLeanAngle + detailWind + gust) * _WindStrength;
                
                // 6. LOKAL VARYASYON (her çim yaprağı biraz farklı tepki verir)
                float phaseShift = rand3 * PI * 2.0;
                float localWave = sin(time * 2.0 + phaseShift) * 0.15;
                totalWindStrength += localWave;
                
                // Yüksekliğe bağlı etki (üst kısım daha çok etkilenir)
                float windEffect = totalWindStrength * heightCurve;
                
                // Rüzgar yönünü vektöre çevir
                float2 windVector = float2(cos(windDir), sin(windDir));
                
                // Pozisyona uygula
                worldPos.x += windEffect * windVector.x;
                worldPos.z += windEffect * windVector.y;
                
                // Y ekseninde hafif hareket (çim hoplar)
                float yDisplacement = abs(sin(time * 1.5 + phaseShift)) * windEffect * 0.12;
                worldPos.y += yDisplacement;
                
                // Dalga yoğunluğunu kaydet (görsel feedback için)
                o.windIntensity = windLeanAngle;
                
                o.vertex = mul(UNITY_MATRIX_VP, worldPos);
                o.height = heightPercent;
                o.worldPos = worldPos.xyz;
                
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Gradient: Uç rengi sadece en üstte (0.7'den sonra başlar)
                // smoothstep kullanarak daha yumuşak geçiş
                float tipBlend = smoothstep(0.7, 1.0, i.height);
                fixed4 col = lerp(_Color, _TipColor, tipBlend);
                
                // Rüzgar yoğunluğuna göre hafif renk değişimi
                float windShade = i.windIntensity * 0.08;
                
                // Geliştirilmiş gölgeleme
                float noiseShade = noise12(i.worldPos.xz * 2.0) * 0.15;
                float shade = 0.65 + i.height * 0.35 + noiseShade - windShade;
                col.rgb *= shade;
                
                return col;
            }
            ENDCG
        }
    }
}