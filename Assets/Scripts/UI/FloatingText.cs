using UnityEngine;

// World-space text that rises and fades. Used for pickups, damage, XP, hints.
public class FloatingText : MonoBehaviour
{
    TextMesh tm;
    float life = 1.2f;
    float maxLife = 1.2f;

    static Font cachedFont;

    public static Font DefaultFont()
    {
        if (cachedFont != null) return cachedFont;
        try { cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        catch { }
        if (cachedFont == null)
        {
            try { cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
            catch { }
        }
        return cachedFont;
    }

    public static TextMesh MakeLabel(Transform parent, string text, float charSize, int fontSize,
        Color color, TextAnchor anchor)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        var tm = go.AddComponent<TextMesh>();
        var font = DefaultFont();
        if (font != null)
        {
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }
        tm.text = text;
        tm.characterSize = charSize;
        tm.fontSize = fontSize;
        tm.color = color;
        tm.anchor = anchor;
        return tm;
    }

    public static void Show(string text, Vector3 pos, Color color)
    {
        var go = new GameObject("FloatingText");
        go.transform.position = pos;
        var ft = go.AddComponent<FloatingText>();
        ft.tm = MakeLabel(go.transform, text, 0.02f, 40, color, TextAnchor.MiddleCenter);
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) { Destroy(gameObject); return; }

        transform.position += Vector3.up * 0.6f * Time.deltaTime;
        var cam = Camera.main;
        if (cam != null)
        {
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
        if (tm != null)
        {
            var c = tm.color;
            c.a = Mathf.Clamp01(life / (maxLife * 0.5f));
            tm.color = c;
        }
    }
}
