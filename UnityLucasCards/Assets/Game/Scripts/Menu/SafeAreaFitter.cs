using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Insets a full-stretch RectTransform to the device safe area, and keeps dialogs inside it.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    static readonly string[] OverlayNames = { "HowModal", "Guide", "BattleMenu", "LogModal" };

    Rect last;
    int lastWidth;
    int lastHeight;

    void OnEnable()
    {
        Apply();
    }

    void Update()
    {
        if (Screen.safeArea != last || Screen.width != lastWidth || Screen.height != lastHeight)
            Apply();
    }

    void Apply()
    {
        var area = Screen.safeArea;
        last = area;
        lastWidth = Screen.width;
        lastHeight = Screen.height;
        if (lastWidth <= 0 || lastHeight <= 0)
            return;

        Vector2 min;
        Vector2 max;
        Anchors(area, lastWidth, lastHeight, out min, out max);
        var rect = (RectTransform)transform;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        PullOverlays();
    }

    public void FitNow()
    {
        PullOverlays();
    }

    public static void Anchors(Rect area, float width, float height, out Vector2 min, out Vector2 max)
    {
        min = new Vector2(area.xMin / width, area.yMin / height);
        max = new Vector2(area.xMax / width, area.yMax / height);
    }

    void PullOverlays()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;
        for (int i = 0; i < OverlayNames.Length; i++)
        {
            var child = canvas.transform.Find(OverlayNames[i]);
            if (child == null || child.parent == transform) continue;
            child.SetParent(transform, false);
            var element = child.GetComponent<LayoutElement>();
            if (element == null) element = child.gameObject.AddComponent<LayoutElement>();
            element.ignoreLayout = true;
            child.SetAsLastSibling();
        }
        FitHowCard();
    }

    void FitHowCard()
    {
        var modal = transform.Find("HowModal");
        if (modal == null) return;
        var card = modal.Find("Card") as RectTransform;
        if (card == null) return;
        var safe = (RectTransform)transform;
        float heightLimit = safe.rect.height - 64f;
        float widthLimit = safe.rect.width - 64f;
        if (heightLimit < 480f || widthLimit < 240f) return;
        float height = heightLimit < 1500f ? heightLimit : 1500f;
        float width = widthLimit < 920f ? widthLimit : 920f;
        card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
        card.sizeDelta = new Vector2(width, height);
    }
}
