using UnityEngine;

[RequireComponent(typeof(Camera))]
public class Frame : MonoBehaviour
{
    public const float Width = 4.4f;
    public const float Height = 5.5f;

    [SerializeField] RectTransform barA;
    [SerializeField] RectTransform barB;
    [SerializeField] RectTransform hud;

    Camera cam;
    int width;
    int height;

    void OnEnable()
    {
        cam = GetComponent<Camera>();
        Fit();
    }

    void Update()
    {
        if (width != Screen.width || height != Screen.height)
            Fit();
    }

    void Fit()
    {
        width = Screen.width;
        height = Screen.height;
        float w = Mathf.Max(1, width);
        float h = Mathf.Max(1, height);
        const float field = Width / Height;
        float hudRatio = hud == null ? 0 : hud.sizeDelta.y / hud.sizeDelta.x;
        float totalAspect = 1 / (1 / field + hudRatio);

        float arenaW = Mathf.Min(w, h * totalAspect);
        float arenaH = arenaW / field;
        float hudH = arenaW * hudRatio;
        float x = Mathf.Max(0, (w - arenaW) / (2 * w));
        float y = Mathf.Max(0, (h - arenaH - hudH) / (2 * h));
        cam.rect = new Rect(x, y, arenaW / w, arenaH / h);
        cam.aspect = field;

        if (hud != null)
        {
            float scale = arenaW / hud.sizeDelta.x;
            Vector2 anchor = new Vector2(0.5f, y + (arenaH + hudH / 2) / h);
            hud.anchorMin = anchor;
            hud.anchorMax = anchor;
            hud.anchoredPosition = Vector2.zero;
            hud.localScale = new Vector3(scale, scale, 1);
        }

        if (w / h >= totalAspect)
        {
            float edge = Edge(x, width);
            Place(barA, Vector2.zero, new Vector2(edge, 1));
            Place(barB, new Vector2(1 - edge, 0), Vector2.one);
        }
        else
        {
            float edge = Edge(y, height);
            Place(barA, Vector2.zero, new Vector2(1, edge));
            Place(barB, new Vector2(0, 1 - edge), Vector2.one);
        }
    }

    static float Edge(float gap, int size)
    {
        if (gap <= 0)
            return 0;

        float pad = 1f / Mathf.Max(1, size);
        return gap + Mathf.Min(pad, (0.5f - gap) * 0.5f);
    }

    static void Place(RectTransform bar, Vector2 min, Vector2 max)
    {
        if (bar == null)
            return;

        bar.anchorMin = min;
        bar.anchorMax = max;
        bar.offsetMin = Vector2.zero;
        bar.offsetMax = Vector2.zero;
        bar.gameObject.SetActive(max.x > min.x && max.y > min.y);
    }
}
