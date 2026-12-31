// uv.x = blade height (m), uv.y = 0 at root, 1 at tip
float _WindStrength, _WindSpeed;
float4 _WindDir;
float4 _TrainPos;      // set by TrainWind.cs
float _TrainStrength;  // 0 = no train
float _TrainRadius;

float3 ApplyWind(float3 ws, float2 uv)
{
    float bend = uv.y * uv.y * uv.x;
    float2 dir = normalize(_WindDir.xz + 1e-4);
    float phase = dot(ws.xz, dir) * 1.3 - _Time.y * _WindSpeed;
    float sway = sin(phase) + 0.35 * sin(phase * 2.7 + ws.x * 3.1 + ws.z * 1.7);
    float2 offset = dir * sway * _WindStrength;

    float2 away = ws.xz - _TrainPos.xz;
    float radius = max(_TrainRadius, 0.01);
    float d2 = dot(away,away);
    [branch] if (_TrainStrength != 0 && d2 < radius*radius)
    {
        float dist = sqrt(d2);
        float gust = saturate(1 - dist / radius) * _TrainStrength;
        offset += away / max(dist, 0.01) * gust * (0.8 + 0.2 * sin(_Time.y * 17 + ws.x * 5));
    }

    ws.xz += offset * bend;
    ws.y -= dot(offset, offset) * bend * 0.3;
    return ws;
}
