using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sizes a centered child image so it covers this rect without stretching.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class MenuBackgroundCover : MonoBehaviour
{
    [SerializeField] Image image;

    void OnEnable()
    {
        Fit();
    }

    void OnRectTransformDimensionsChange()
    {
        Fit();
    }

    public void Fit()
    {
        if (image == null)
            return;
        var sprite = image.sprite;
        var host = (RectTransform)transform;
        var self = image.rectTransform;
        if (sprite == null || host.rect.width <= 1f || host.rect.height <= 1f)
            return;

        var scale = Mathf.Max(host.rect.width / sprite.rect.width, host.rect.height / sprite.rect.height);
        self.anchorMin = self.anchorMax = new Vector2(0.5f, 0.5f);
        self.pivot = new Vector2(0.5f, 0.5f);
        self.anchoredPosition = Vector2.zero;
        self.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, sprite.rect.width * scale);
        self.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, sprite.rect.height * scale);
    }
}
