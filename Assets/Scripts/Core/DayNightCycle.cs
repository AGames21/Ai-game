using UnityEngine;

// Rotating sun, ambient/fog color blend, and a clock other systems can read.
public class DayNightCycle : MonoBehaviour
{
    public float dayLengthSeconds = 420f;

    // 0 = midnight, 0.25 = sunrise-ish, 0.5 = noon, 0.75 = sunset-ish
    public float Time01 { get; private set; } = 0.32f;

    public bool IsNight => Time01 < 0.23f || Time01 > 0.79f;

    Light sun;

    static readonly Color DayAmbient = new Color(0.55f, 0.58f, 0.62f);
    static readonly Color NightAmbient = new Color(0.08f, 0.1f, 0.18f);
    static readonly Color DayFog = new Color(0.65f, 0.78f, 0.88f);
    static readonly Color NightFog = new Color(0.03f, 0.05f, 0.1f);

    public static DayNightCycle Create()
    {
        var go = new GameObject("DayNight");
        var cycle = go.AddComponent<DayNightCycle>();

        var sunGo = new GameObject("Sun");
        sunGo.transform.SetParent(go.transform, false);
        cycle.sun = sunGo.AddComponent<Light>();
        cycle.sun.type = LightType.Directional;
        cycle.sun.shadows = LightShadows.Hard;
        cycle.sun.color = new Color(1f, 0.96f, 0.88f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 60f;
        RenderSettings.fogEndDistance = 260f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

        cycle.Apply();
        return cycle;
    }

    public void SkipToMorning()
    {
        Time01 = 0.28f;
        Apply();
    }

    void Update()
    {
        Time01 += UnityEngine.Time.deltaTime / dayLengthSeconds;
        if (Time01 >= 1f) Time01 -= 1f;
        Apply();
    }

    void Apply()
    {
        if (sun == null) return;

        float sunAngle = Time01 * 360f - 90f;
        sun.transform.rotation = Quaternion.Euler(sunAngle, -35f, 0);

        // Daylight factor: 1 at noon, 0 at night
        float dayFactor = Mathf.Clamp01(Mathf.Sin(Time01 * Mathf.PI * 2f - Mathf.PI * 0.5f) * 1.6f + 0.5f);

        sun.intensity = Mathf.Lerp(0.02f, 1.15f, dayFactor);
        RenderSettings.ambientLight = Color.Lerp(NightAmbient, DayAmbient, dayFactor);
        RenderSettings.fogColor = Color.Lerp(NightFog, DayFog, dayFactor);

        var cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.Lerp(NightFog, new Color(0.5f, 0.75f, 0.92f), dayFactor);
        }
    }

    public string ClockText()
    {
        int minutes = Mathf.FloorToInt(Time01 * 24f * 60f);
        return $"{minutes / 60:00}:{minutes % 60:00}" + (IsNight ? " (night)" : "");
    }
}
