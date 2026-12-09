using UnityEngine;

public interface ISoundPlayer
{
    void Play(SoundData sound, float bgmVolumeCap = 1f);
}

public class SoundHub : MonoBehaviour, ISoundPlayer
{
    [Header("BGM再生用AudioSource(クロスフェード用に2つ)")]
    [SerializeField, Label("BGM再生元A")] private AudioSource bgmSourceA;
    [SerializeField, Label("BGM再生元B")] private AudioSource bgmSourceB;

    [Header("SE再生用AudioSource")]
    [SerializeField, Label("SE再生元")] private AudioSource seSource;

    private SoundManager soundManager;

    private void Awake()
    {
        soundManager = new SoundManager(bgmSourceA, bgmSourceB, seSource);
    }

    public void Play(SoundData sound, float bgmVolumeCap = 1f)
    {
        if (sound == null || soundManager == null) return;

        _ = soundManager.Play(sound, bgmVolumeCap);
    }

    // グラフの「サウンドを再生」ノード用(設定をSoundDataではなく値で受け取る)。
    public void Play(SoundType type, AudioClip audioClip, float volume, float fadeDuration, float delay, float bgmVolumeCap = 1f)
    {
        if (soundManager == null) return;

        _ = soundManager.Play(type, audioClip, volume, fadeDuration, delay, bgmVolumeCap);
    }
}
