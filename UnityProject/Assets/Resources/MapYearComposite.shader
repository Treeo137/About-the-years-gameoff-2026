Shader "Hidden/GameOff/MapYearComposite"
{
    Properties
    {
        _MainTex ("Camera", 2D) = "white" {}
        _Effect1 ("Linear burn 1", 2D) = "white" {}
        _Effect2 ("Golden sunlight", 2D) = "white" {}
        _Effect3 ("Overlay 3", 2D) = "gray" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Effect1, _Effect2, _Effect3;
            float4 _MainTex_TexelSize, _MapRect, _MapPixels, _Past2015, _Noise2015, _Past2014, _LayerEnabled;
            float _YearMode, _SunlightBlend, _FilmGrain;

            // Keep world/effect UVs bottom-up even when a platform supplies an inverted RT.
            float2 CameraUV(float2 viewportUV)
            {
                #if UNITY_UV_STARTS_AT_TOP
                    if (_MainTex_TexelSize.y < 0.0) viewportUV.y = 1.0 - viewportUV.y;
                #endif
                return viewportUV;
            }

            float Hash(float2 cell)
            {
                return frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
            }

            float3 DisplayRGB(float3 color)
            {
                #if defined(UNITY_COLORSPACE_GAMMA)
                    return color;
                #else
                    return LinearToGammaSpace(color);
                #endif
            }

            float3 RenderRGB(float3 color)
            {
                #if defined(UNITY_COLORSPACE_GAMMA)
                    return color;
                #else
                    return GammaToLinearSpace(color);
                #endif
            }

            float3 LinearBurn(float3 baseColor, float4 layer, float enabled)
            {
                return lerp(baseColor, max(0.0, baseColor + DisplayRGB(layer.rgb) - 1.0), layer.a * enabled);
            }

            float3 Overlay(float3 baseColor, float4 layer, float enabled)
            {
                float3 blendColor = DisplayRGB(layer.rgb);
                float3 result = lerp(2.0 * baseColor * blendColor,
                    1.0 - 2.0 * (1.0 - baseColor) * (1.0 - blendColor), step(0.5, baseColor));
                return lerp(baseColor, result, layer.a * enabled);
            }

            float4 frag(v2f_img input) : SV_Target
            {
                float2 uv = input.uv;
                float2 mapUV = (uv - _MapRect.xy) / max(_MapRect.zw, float2(0.0001, 0.0001));
                // Keep camera clear color and space beyond the map untouched.
                float4 original = tex2D(_MainTex, CameraUV(uv));
                if (any(mapUV < 0.0) || any(mapUV > 1.0)) return original;
                float3 originalRGB = DisplayRGB(original.rgb);
                float3 color = originalRGB;
                float visible = smoothstep(0.0, 0.04, max(color.r, max(color.g, color.b)));
                if (visible <= 0.0) return original;
                if (_YearMode == 1.0)
                {
                    // Lower spatial resolution and color depth, without bending the map.
                    float blockSize = max(1.0, _Past2015.y);
                    float2 cells = max(1.0, floor(_MapPixels.xy / blockSize));
                    float2 blockUV = (floor(mapUV * cells) + 0.5) / cells;
                    float3 blockColor = DisplayRGB(tex2D(_MainTex,
                        CameraUV(_MapRect.xy + blockUV * _MapRect.zw)).rgb);
                    color = lerp(color, blockColor, _Past2015.z);
                    float levels = max(8.0, _Past2015.w);
                    float2 nativePixel = floor(mapUV * _MapPixels.xy);
                    float dither = Hash(nativePixel + 19.0) - 0.5;
                    color = saturate(floor(color * levels + 0.5 + dither * 0.4) / levels);
                    float luminance = dot(color, float3(0.299, 0.587, 0.114));
                    float3 dreamTint = lerp(float3(0.68, 0.87, 1.0), float3(1.0, 0.83, 0.94), luminance);
                    color = lerp(color, dreamTint, _Noise2015.z * visible);
                    color = lerp(color, float3(0.94, 0.96, 1.0), _Past2015.x * visible);
                    // Sparse, stable RGB speckles. No flickering or geometric warp.
                    float speckle = step(1.0 - _Noise2015.x, Hash(nativePixel));
                    float3 noiseColor = float3(Hash(nativePixel + 7.0),
                        Hash(nativePixel + 41.0), Hash(nativePixel + 83.0));
                    color = saturate(color + (noiseColor * 2.0 - 1.0) * speckle * _Noise2015.y * visible);
                    color = lerp(originalRGB, color, visible);
                }
                else if (_YearMode == 2.0)
                {
                    float luminance = dot(color, float3(0.299, 0.587, 0.114));
                    color = lerp(luminance.xxx, color, _Past2014.y);
                    // Channel grading warms the image without lifting dark areas to yellow.
                    color *= lerp(float3(1.0, 1.0, 1.0), float3(1.08, 1.01, 0.58), _Past2014.x);
                    color = saturate((color - 0.5) * _Past2014.w + 0.5);
                    float grain = (Hash(floor(mapUV * _MapPixels.xy) + 53.0) * 2.0 - 1.0) * _FilmGrain;
                    color = saturate(color + grain * saturate(4.0 * luminance * (1.0 - luminance)) * visible);
                    float2 distanceFromCenter = (mapUV - 0.5) * 2.0;
                    color *= 1.0 - _Past2014.z * saturate(dot(distanceFromCenter, distanceFromCenter) * 0.5);
                }
                else
                {
                    // Composite after every World/Foreground sprite, including balcony parts.
                    color = LinearBurn(color, tex2D(_Effect1, mapUV), _LayerEnabled.x);
                    float4 sunlight = tex2D(_Effect2, mapUV);
                    color = _SunlightBlend < 0.5 ? Overlay(color, sunlight, _LayerEnabled.y) :
                        LinearBurn(color, sunlight, _LayerEnabled.y);
                    color = Overlay(color, tex2D(_Effect3, mapUV), _LayerEnabled.z);
                }
                return float4(RenderRGB(color), original.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
