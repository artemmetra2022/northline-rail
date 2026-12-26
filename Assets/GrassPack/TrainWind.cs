using UnityEngine;

[DisallowMultipleComponent]
public sealed class TrainWind : MonoBehaviour
{
    // Centre of the verge is ~8 m from the track axis.
    public float radius = 11f;
    public float maxStrength = 1f;
    public float fullSpeed = 20f;
    float strength;

    // Called after positioning the locomotive, even when cab view hides its renderer.
    public void Present(float speedKmh, Transform leadingSection = null)
    {
        float speed = Mathf.Abs(speedKmh) / 3.6f;
        float target = Mathf.Clamp01(speed / Mathf.Max(.1f, fullSpeed)) * maxStrength;
        strength = Mathf.MoveTowards(strength, target, Time.unscaledDeltaTime * 2f);
        Shader.SetGlobalVector("_TrainPos", leadingSection ? leadingSection.position : transform.position);
        Shader.SetGlobalFloat("_TrainRadius", radius);
        Shader.SetGlobalFloat("_TrainStrength", strength);
    }

    void OnDisable()
    {
        strength = 0f;
        Shader.SetGlobalFloat("_TrainStrength", 0f);
    }
}
