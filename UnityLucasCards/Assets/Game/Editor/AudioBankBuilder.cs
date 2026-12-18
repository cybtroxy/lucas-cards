using UnityEditor;
using UnityEngine;

/// <summary>
/// Points the runtime audio bank at the imported mp3 files.
/// </summary>
public static class AudioBankBuilder
{
    const string Path = "Assets/Game/Resources/Audio/AudioBank.asset";

    [MenuItem("Lucas Cards/Build Audio Bank")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Game/Resources"))
            AssetDatabase.CreateFolder("Assets/Game", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Game/Resources/Audio"))
            AssetDatabase.CreateFolder("Assets/Game/Resources", "Audio");

        var bank = AssetDatabase.LoadAssetAtPath<AudioBank>(Path);
        if (bank == null)
        {
            bank = ScriptableObject.CreateInstance<AudioBank>();
            AssetDatabase.CreateAsset(bank, Path);
        }
        bank.selectMusic = Clip(GameAssets.ShopLoop);
        bank.battleMusic = Clip(GameAssets.BattleLoop);
        bank.denial = Clip(GameAssets.Denial);
        bank.shopPick = Clip(GameAssets.ShopPick);
        bank.hitEnemy = Clip(GameAssets.HitEnemy);
        bank.hitPlayer = Clip(GameAssets.HitPlayer);
        bank.heal = Clip(GameAssets.Heal);
        bank.deathSingle = Clip(GameAssets.DeathSingle);
        bank.deathDouble = Clip(GameAssets.DeathDouble);
        bank.roundWin = Clip(GameAssets.RoundWin);
        bank.roundLose = Clip(GameAssets.RoundLose);
        bank.matchWin = Clip(GameAssets.MatchWin);
        bank.matchLose = Clip(GameAssets.MatchLose);
        EditorUtility.SetDirty(bank);
        AssetDatabase.SaveAssets();
        Debug.Log("Audio bank saved.");
    }

    static AudioClip Clip(string assetPath)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
        if (clip == null) Debug.LogError("Missing audio clip " + assetPath);
        return clip;
    }
}
