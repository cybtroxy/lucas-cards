using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Drags one deck cell. A tap still reaches the card button; a drag reorders.
/// </summary>
public sealed class DeckDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int Index;
    public SelectScreen Screen;

    RectTransform rect;
    Canvas canvas;

    void Awake()
    {
        rect = (RectTransform)transform;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (Screen == null || Screen.ShopLocked) return;
        canvas = GetComponentInParent<Canvas>();
        Screen.BeginDeckDrag(rect);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (Screen == null || Screen.ShopLocked || rect == null) return;
        float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        rect.anchoredPosition += eventData.delta / scale;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (Screen == null) return;
        Screen.EndDeckDrag(Index, eventData.position);
    }
}
