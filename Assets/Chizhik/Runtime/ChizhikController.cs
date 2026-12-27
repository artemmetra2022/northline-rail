using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Drives the supplied prefab. Distances are metres. +Z points toward cab A.
/// Disable this component to play baked clips on the same transforms.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
[AddComponentMenu("Chizhik/Tram Controller")]
public sealed class ChizhikController : MonoBehaviour
{
    [System.Serializable]
    public struct Controls
    {
        [Header("Doors")]
        [Tooltip("Открыть левый борт по ходу к кабине A.")] public bool leftDoors;
        [Tooltip("Открыть правый борт по ходу к кабине A.")] public bool rightDoors;

        [Header("Running gear")]
        [Tooltip("Вращать колёса по фактическому смещению корня.")] public bool followTransform;
        [Tooltip("Скорость для имитации качения на месте, км/ч. Минус означает задний ход.")]
        [Range(-75f, 75f)] public float manualSpeedKmh;
        [Tooltip("Поворот передней секции относительно средней, в градусах.")]
        [Range(-13f, 13f)] public float frontYaw;
        [Tooltip("Поворот задней секции относительно средней, в градусах.")]
        [Range(-13f, 13f)] public float rearYaw;

        [Header("Equipment")]
        [Tooltip("Поднять передний токоприёмник.")] public bool pantographA;
        [Tooltip("Поднять задний токоприёмник.")] public bool pantographB;
        [Tooltip("Включить стеклоочистители обеих кабин.")] public bool wipers;

        [Header("Lighting")]
        [Tooltip("Включить белые фары и красные хвостовые огни.")] public bool exteriorLights;
        [Tooltip("Включить световые панели салона.")] public bool interiorLights;
        [Tooltip("Поменять местами головные и хвостовые огни.")] public bool cabB;
        [Tooltip("Левый указатель. Для аварийной сигнализации включите оба.")] public bool leftSignal;
        [Tooltip("Правый указатель. Для аварийной сигнализации включите оба.")] public bool rightSignal;
    }

    public Controls controls = new Controls {
        followTransform = true, pantographA = true, exteriorLights = true, interiorLights = true
    };
    [Min(0.1f), Tooltip("Время полного хода дверей в одну сторону, с.")]
    public float doorSeconds = 1.65f;
    [Min(0.1f), Tooltip("Время подъёма или опускания токоприёмника, с.")]
    public float pantographSeconds = 2.8f;
    [Min(0.1f), Tooltip("Время движения щётки туда и обратно, с.")]
    public float wiperSeconds = 1.7f;

    public float SpeedKmh { get; private set; }
    public float LeftDoorProgress { get; private set; }
    public float RightDoorProgress { get; private set; }
    public bool DoorsClosed => !controls.leftDoors && !controls.rightDoors
        && LeftDoorProgress <= 0f && RightDoorProgress <= 0f;

    public void SetDoors(bool left, bool right)
    {
        controls.leftDoors = left;
        controls.rightDoors = right;
    }

    /// <summary>Changes wheel rotation only. Does not move the root.</summary>
    public void SetManualSpeed(float kmh)
    {
        controls.followTransform = false;
        controls.manualSpeedKmh = kmh;
    }

    public void UseTransformSpeed() => controls.followTransform = true;

    public void SetArticulation(float frontDeg, float rearDeg)
    {
        controls.frontYaw = Mathf.Clamp(frontDeg, -13f, 13f);
        controls.rearYaw = Mathf.Clamp(rearDeg, -13f, 13f);
    }

    public void SetPantographs(bool a, bool b)
    {
        controls.pantographA = a;
        controls.pantographB = b;
    }

    public void SetWipers(bool on) => controls.wipers = on;

    public void SetLights(bool exterior, bool interior, bool cabB)
    {
        controls.exteriorLights = exterior;
        controls.interiorLights = interior;
        controls.cabB = cabB;
    }

    public void SetIndicators(bool left, bool right)
    {
        controls.leftSignal = left;
        controls.rightSignal = right;
    }

    const float WheelRadius = 0.305f;
    const float PlugPhase = 0.22f;
    const float FlashPeriod = 0.8f;
    readonly Transform[] leaves = new Transform[20];
    readonly Vector3[] closed = new Vector3[20];
    readonly Transform[] axles = new Transform[8];
    readonly Transform[] ends = new Transform[2];
    readonly Transform[] bellows = new Transform[2];
    readonly Transform[] wipers = new Transform[2];
    readonly Transform[] pans = new Transform[6];
    readonly float[] panProgress = { 1f, 0f };
    readonly float[] yaw = new float[2];
    readonly Renderer[][] lights = new Renderer[11][];
    Vector3 previousPosition;
    float wheelAngle, wiperPhase, flashTime;
    int previousMask = -1;

    void Awake()
    {
        var map = new Dictionary<string, Transform>();
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            map[t.name] = t;

        var missing = new List<string>();
        for (int i = 0; i < leaves.Length; i++)
        {
            string key = "Door_" + (i < 10 ? "L" : "R") + ((i % 10) / 2 + 1)
                + (i % 2 == 0 ? "_F" : "_B");
            leaves[i] = FindNode(map, key, missing);
            if (leaves[i]) closed[i] = leaves[i].localPosition;
        }

        for (int i = 0; i < axles.Length; i++)
            axles[i] = FindNode(map, "Axle_" + (i + 1).ToString("00"), missing);

        for (int i = 0; i < 2; i++)
        {
            string cab = i == 0 ? "A" : "B";
            ends[i] = FindNode(map, "Section_" + cab, missing);
            bellows[i] = FindNode(map, "Bellows_" + cab, missing);
            wipers[i] = FindNode(map, "Wiper_" + cab, missing);
            string pan = "Pantograph_" + cab + "_";
            pans[3*i] = FindNode(map, pan + "Lower", missing);
            pans[3*i+1] = FindNode(map, pan + "Upper", missing);
            pans[3*i+2] = FindNode(map, pan + "Head", missing);
        }

        string[] names = { "Headlights_A", "Tail_B", "Headlights_B", "Tail_A",
            "Indicator_LA", "Indicator_LB", "Indicator_RA", "Indicator_RB",
            "CabinLights_A", "CabinLights_B", "CabinLights_C" };
        for (int i = 0; i < names.Length; i++)
        {
            Transform t = FindNode(map, names[i], missing);
            if (t) lights[i] = t.GetComponentsInChildren<Renderer>(true);
        }

        if (missing.Count > 0)
            Debug.LogWarning("Chizhik: отсутствуют узлы " + string.Join(", ", missing), this);
    }

    static Transform FindNode(Dictionary<string, Transform> map, string key, List<string> missing)
    {
        if (map.TryGetValue(key, out Transform node)) return node;
        missing.Add(key);
        return null;
    }

    void OnEnable()
    {
        previousPosition = transform.position;
        previousMask = -1;
        UpdateLights(0f);
    }

    void LateUpdate() => Tick(Time.deltaTime);

    void Tick(float dt)
    {
        if (dt <= 0f) return;
        float metres = controls.followTransform
            ? Vector3.Dot(transform.position - previousPosition, transform.forward)
            : controls.manualSpeedKmh * dt / 3.6f;
        previousPosition = transform.position;
        SpeedKmh = metres * 3.6f / dt;
        wheelAngle = Mathf.Repeat(wheelAngle + metres * Mathf.Rad2Deg / WheelRadius, 360f);
        var spin = Quaternion.Euler(wheelAngle, 0f, 0f);
        for (int i = 0; i < axles.Length; i++)
            if (axles[i]) axles[i].localRotation = spin;

        float doorStep = dt / Mathf.Max(0.1f, doorSeconds);
        LeftDoorProgress = Advance(LeftDoorProgress, controls.leftDoors, doorStep);
        RightDoorProgress = Advance(RightDoorProgress, controls.rightDoors, doorStep);
        MoveDoors(0, -1f, LeftDoorProgress);
        MoveDoors(10, 1f, RightDoorProgress);

        // A stopped wiper completes its current sweep and returns to zero.
        float phaseStep = dt / Mathf.Max(0.1f, wiperSeconds);
        if (controls.wipers) wiperPhase = Mathf.Repeat(wiperPhase + phaseStep, 1f);
        else if (wiperPhase > 0f)
        {
            wiperPhase += phaseStep;
            if (wiperPhase >= 1f) wiperPhase = 0f;
        }
        float sweep = 33.5f * (1f - Mathf.Cos(2f * Mathf.PI * wiperPhase));

        for (int i = 0; i < 2; i++)
        {
            bool front = i == 0;
            float target = Mathf.Clamp(front ? controls.frontYaw : controls.rearYaw, -13f, 13f);
            yaw[i] = Mathf.MoveTowards(yaw[i], target, dt * 26f);
            if (ends[i]) ends[i].localRotation = Quaternion.Euler(0f, yaw[i], 0f);
            if (bellows[i]) bellows[i].localRotation = Quaternion.Euler(0f, yaw[i] * 0.5f, 0f);
            if (wipers[i]) wipers[i].localRotation = Quaternion.AngleAxis(front ? -sweep : sweep, new Vector3(0f, front ? .245f : -.245f, 1f));
            panProgress[i] = Advance(panProgress[i], front ? controls.pantographA : controls.pantographB,
                dt / Mathf.Max(0.1f, pantographSeconds));

            // A starts raised, B starts folded. The shoe stays horizontal.
            float u = Mathf.SmoothStep(0f, 1f, panProgress[i]);
            float d = 43f * (front ? 1f-u : u);
            for (int segment = 0; segment < 3; segment++)
            {
                Transform part = pans[3*i + segment];
                if (part) part.localRotation = Quaternion.Euler(segment == 1 ? -2f*d : d, 0f, 0f);
            }
        }
        UpdateLights(dt);
    }

    static float Advance(float t, bool up, float step) => Mathf.MoveTowards(t, up ? 1f : 0f, step);

    void MoveDoors(int first, float sign, float t)
    {
        // Both motions are absolute so reversing mid-travel retraces the path.
        float x = sign * 0.095f * Mathf.SmoothStep(0f, 1f, t / PlugPhase);
        float z = 0.67f * Mathf.SmoothStep(0f, 1f, (t - PlugPhase) / (1f - PlugPhase));
        for (int i = first; i < first + 10; i++)
            if (leaves[i]) leaves[i].localPosition = closed[i] + new Vector3(x, 0f, i % 2 == 0 ? z : -z);
    }

    void UpdateLights(float dt)
    {
        bool signaling = controls.leftSignal || controls.rightSignal;
        flashTime = signaling ? Mathf.Repeat(flashTime + dt, FlashPeriod) : 0f;
        bool flash = flashTime < FlashPeriod * 0.5f;
        int mask = controls.exteriorLights ? (controls.cabB ? 12 : 3) : 0;
        if (controls.leftSignal && flash) mask |= 3 << 4;
        if (controls.rightSignal && flash) mask |= 3 << 6;
        if (controls.interiorLights) mask |= 7 << 8;
        if (mask == previousMask) return;
        previousMask = mask;
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null) continue;
            bool lit = (mask & (1 << i)) != 0;
            foreach (Renderer lamp in lights[i])
                if (lamp) lamp.enabled = lit;
        }
    }
}

