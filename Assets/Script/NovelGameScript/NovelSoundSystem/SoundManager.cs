using UnityEngine;
using System.Threading.Tasks;
using MyTween;

public class SoundManager
{
    private AudioSource current;
    private AudioSource next;
    private readonly AudioSource seSource;
    private readonly SoundExecutor executor = new();

    public SoundManager(AudioSource bgmSourceA, AudioSource bgmSourceB, AudioSource seSource)
    {
        current = bgmSourceA;
        next = bgmSourceB;
        this.seSource = seSource;
    }

    public Task Play(SoundData sound, float bgmVolumeCap = 1f)
    {
        if (sound == null)
        {
            Debug.LogWarning("Play: SoundDataが未設定です。再生をスキップします。");
            return Task.CompletedTask;
        }

        return Play(sound.type, sound.audioClip, sound.volume, sound.fadeDuration, sound.delay, bgmVolumeCap);
    }

    public async Task Play(SoundType type, AudioClip audioClip, float volume, float fadeDuration, float delay, float bgmVolumeCap = 1f)
    {
        if (audioClip == null)
        {
            Debug.LogWarning("Play: AudioClipが未設定です。再生をスキップします。");
            return;
        }

        if (delay > 0f)
        {
            await TweenActions.AnimateAsync(delay, null, _ => { });
        }

        switch (type)
        {
            case SoundType.BGM:
                await SwitchBGM(audioClip, volume, fadeDuration, bgmVolumeCap);
                break;
            case SoundType.SE:
                executor.PlayOneShot(seSource, audioClip, SoundVolumeSettings.SeVolume);
                break;
        }
    }

    private async Task SwitchBGM(AudioClip audioClip, float volume, float fadeDuration, float volumeCap)
    {
        float targetVolume = Mathf.Min(volume, volumeCap) * SoundVolumeSettings.BgmVolume;

        if (current.clip == audioClip)
        {
            current.volume = targetVolume;
            return;
        }

        await executor.CrossFadeAsync(current, next, audioClip, fadeDuration, targetVolume);

        (current, next) = (next, current);
    }
}
