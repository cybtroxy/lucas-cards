using UnityEngine;

/// <summary>
/// The mp3 cues copied from the web game. Loaded from Resources/Audio/AudioBank.
/// </summary>
public sealed class AudioBank : ScriptableObject
{
    public AudioClip selectMusic;
    public AudioClip battleMusic;
    public AudioClip denial;
    public AudioClip shopPick;
    public AudioClip hitEnemy;
    public AudioClip hitPlayer;
    public AudioClip heal;
    public AudioClip deathSingle;
    public AudioClip deathDouble;
    public AudioClip roundWin;
    public AudioClip roundLose;
    public AudioClip matchWin;
    public AudioClip matchLose;
}
