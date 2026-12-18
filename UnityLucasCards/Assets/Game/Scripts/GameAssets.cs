using LucasCards;
using UnityEngine;

/// <summary>
/// Paths and volumes for the imported card art and mp3 cues.
/// </summary>
public static class GameAssets
{
    public const string CatalogResource = "Cards/cards";

    public const float MasterVolume = 0.25f;
    public const float AmbientGain = 0.32f;

    public const string ShopLoop = "Assets/Game/Audio/songs/mixkit-banjo-man-in-africa-822.mp3";
    public const string BattleLoop = "Assets/Game/Audio/loops/SLP_Glitch_Beat_BPM100_18.mp3";
    public const string Denial = "Assets/Game/Audio/shopping/denial.mp3";
    public const string ShopPick = "Assets/Game/Audio/shopping/shop-pick.mp3";
    public const string HitEnemy = "Assets/Game/Audio/battle/hit-enemy.mp3";
    public const string HitPlayer = "Assets/Game/Audio/battle/hit-player.mp3";
    public const string Heal = "Assets/Game/Audio/battle/heal.mp3";
    public const string DeathSingle = "Assets/Game/Audio/battle/death-single.mp3";
    public const string DeathDouble = "Assets/Game/Audio/battle/death-double.mp3";
    public const string RoundWin = "Assets/Game/Audio/battle/round-win.mp3";
    public const string RoundLose = "Assets/Game/Audio/battle/round-lose.mp3";
    public const string MatchWin = "Assets/Game/Audio/battle/match-win.mp3";
    public const string MatchLose = "Assets/Game/Audio/battle/match-lose.mp3";

    public const float DenialVolume = 0.42f;
    public const float ShopPickVolume = 0.38f;
    public const float HitVolume = 0.62f;
    public const float HealVolume = 0.55f;
    public const float DeathVolume = 0.65f;
    public const float RoundVolume = 0.58f;
    public const float MatchVolume = 0.62f;

    public static string Thumb(string artUrl)
    {
        return "Assets/Game/Art/Cards/sm/sm_" + artUrl;
    }

    public static string Border(int level)
    {
        return "Assets/Game/Art/Cards/border/border-" + level + ".png";
    }

    public const string CardPrefab = "Assets/Game/Prefabs/Card.prefab";
    public const string CardArtCatalogPath = "Assets/Game/Data/CardArtCatalog.asset";

    public static System.Collections.Generic.List<CardDefinition> LoadCatalog()
    {
        var asset = Resources.Load<TextAsset>(CatalogResource);
        if (asset == null) throw new System.InvalidOperationException("Missing Resources/Cards/cards.json");
        return CardCatalog.Parse(asset.text);
    }
}
