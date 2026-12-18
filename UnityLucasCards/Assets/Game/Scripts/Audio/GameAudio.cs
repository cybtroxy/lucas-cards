using UnityEngine;

/// <summary>
/// Music and cues. Sound stays off until the player turns it on, matching the web.
/// The first button press unlocks playback for mobile browsers.
/// </summary>
public sealed class GameAudio : MonoBehaviour
{
    const string EnabledKey = "lucasCardsSoundEnabled";
    const string VolumeKey = "lucasCardsSoundVolume";

    enum Bed
    {
        None,
        Select,
        Battle,
    }

    AudioBank bank;
    AudioSource music;
    AudioSource effects;
    Bed bed = Bed.None;
    bool unlocked;
    bool soundOn;
    float master = GameAssets.MasterVolume;

    public bool SoundOn => soundOn;
    public float Master => master;

    public static GameAudio Find()
    {
        var found = FindAnyObjectByType<GameAudio>();
        if (found != null) return found;
        var go = new GameObject("GameAudio");
        DontDestroyOnLoad(go);
        return go.AddComponent<GameAudio>();
    }

    void Awake()
    {
        var found = FindObjectsByType<GameAudio>(FindObjectsSortMode.None);
        if (found.Length > 1)
        {
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);
        soundOn = PlayerPrefs.GetString(EnabledKey, "0") == "1";
        float stored;
        if (!float.TryParse(PlayerPrefs.GetString(VolumeKey, ""), out stored))
            stored = GameAssets.MasterVolume;
        master = Mathf.Clamp01(stored);
        bank = Resources.Load<AudioBank>("Audio/AudioBank");
        music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        effects.volume = master;
    }

    public void NotifyGesture()
    {
        unlocked = true;
        if (soundOn) PlayBed();
    }

    public void EnterSelect()
    {
        bed = Bed.Select;
        if (unlocked && soundOn) PlayBed();
    }

    public void EnterBattle()
    {
        bed = Bed.Battle;
        if (unlocked && soundOn) PlayBed();
    }

    public void Leave()
    {
        bed = Bed.None;
        if (music != null) music.Stop();
    }

    public void SetSoundOn(bool on)
    {
        soundOn = on;
        unlocked = true;
        PlayerPrefs.SetString(EnabledKey, on ? "1" : "0");
        if (!on)
        {
            if (music != null) music.Stop();
            return;
        }
        PlayBed();
    }

    public void SetMaster(float value)
    {
        master = Mathf.Clamp01(value);
        PlayerPrefs.SetString(VolumeKey, master.ToString("0.###"));
        if (effects != null) effects.volume = master;
        if (music != null) music.volume = AmbientVolume();
    }

    public void PlayDenial()
    {
        Play(bank != null ? bank.denial : null, GameAssets.DenialVolume);
    }

    public void PlayShopPick()
    {
        Play(bank != null ? bank.shopPick : null, GameAssets.ShopPickVolume);
    }

    public void PlayHitEnemy()
    {
        Play(bank != null ? bank.hitEnemy : null, GameAssets.HitVolume);
    }

    public void PlayHitPlayer()
    {
        Play(bank != null ? bank.hitPlayer : null, GameAssets.HitVolume);
    }

    public void PlayHeal()
    {
        Play(bank != null ? bank.heal : null, GameAssets.HealVolume);
    }

    public void PlayDeath(bool playerDown, bool rivalDown)
    {
        if (!playerDown && !rivalDown) return;
        if (playerDown && rivalDown) Play(bank != null ? bank.deathDouble : null, GameAssets.DeathVolume);
        else Play(bank != null ? bank.deathSingle : null, GameAssets.DeathVolume);
        if (rivalDown && !playerDown) Play(bank != null ? bank.roundWin : null, GameAssets.RoundVolume);
        if (playerDown && !rivalDown) Play(bank != null ? bank.roundLose : null, GameAssets.RoundVolume);
    }

    public void PlayMatchEnd(LucasCards.BattleWinner winner)
    {
        if (winner == LucasCards.BattleWinner.Player)
            Play(bank != null ? bank.matchWin : null, GameAssets.MatchVolume);
        else if (winner == LucasCards.BattleWinner.Rival)
            Play(bank != null ? bank.matchLose : null, GameAssets.MatchVolume);
    }

    void Play(AudioClip clip, float cue)
    {
        if (!soundOn || master <= 0f || clip == null || effects == null) return;
        effects.PlayOneShot(clip, Mathf.Clamp01(cue));
    }

    void PlayBed()
    {
        if (music == null) return;
        if (!soundOn || !unlocked || bed == Bed.None || bank == null)
        {
            music.Stop();
            return;
        }
        AudioClip clip = bed == Bed.Battle ? bank.battleMusic : bank.selectMusic;
        if (clip == null)
        {
            music.Stop();
            return;
        }
        music.volume = AmbientVolume();
        if (music.isPlaying && music.clip == clip) return;
        music.clip = clip;
        music.loop = true;
        music.Play();
    }

    float AmbientVolume()
    {
        return Mathf.Clamp01(GameAssets.AmbientGain * (soundOn ? master : 0f));
    }
}
