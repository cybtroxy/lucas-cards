using System;
using UnityEngine;

/// <summary>
/// Sprites for every card face, frame, and the battle bars.
/// </summary>
[CreateAssetMenu(menuName = "Lucas Cards/Card Art Catalog")]
public sealed class CardArtCatalog : ScriptableObject
{
    public Sprite[] borders = new Sprite[5];
    public Sprite lupa;
    public Sprite star;
    public Sprite hpIcon;
    public Sprite hpBackground;
    public Sprite hpCap;
    public Sprite hpGreen;
    public Sprite hpYellow;
    public Sprite hpRed;
    public Sprite atkIcon;
    public Sprite atkBackground;
    public Sprite atkCap;
    public string[] artIds = Array.Empty<string>();
    public Sprite[] art = Array.Empty<Sprite>();

    public Sprite BorderFor(int level)
    {
        if (borders == null || borders.Length == 0) return null;
        int index = Mathf.Clamp(level, 1, borders.Length) - 1;
        return borders[index];
    }

    public Sprite ArtFor(string artUrl)
    {
        if (string.IsNullOrEmpty(artUrl) || artIds == null) return null;
        for (int i = 0; i < artIds.Length; i++)
        {
            if (artIds[i] == artUrl) return i < art.Length ? art[i] : null;
        }
        return null;
    }

    public Sprite HpFill(float fraction)
    {
        if (fraction > 0.6f) return hpGreen;
        if (fraction >= 0.3f) return hpYellow;
        return hpRed;
    }
}
