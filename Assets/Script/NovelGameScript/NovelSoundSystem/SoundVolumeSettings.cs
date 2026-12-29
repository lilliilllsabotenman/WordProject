using UnityEngine;

/// <summary>
/// プレイヤーが設定画面で決めるBGM/SEの音量(0〜1)。PlayerPrefsに保存し、次回起動時も引き継ぐ。
/// SoundManagerが再生時に、各サウンドの音量へ掛け合わせる。
/// </summary>
public static class SoundVolumeSettings
{
    private const string BgmKey = "Volume.BGM";
    private const string SeKey = "Volume.SE";
    private const float DefaultVolume = 1f;

    public static float BgmVolume
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat(BgmKey, DefaultVolume));
        set => PlayerPrefs.SetFloat(BgmKey, Mathf.Clamp01(value));
    }

    public static float SeVolume
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat(SeKey, DefaultVolume));
        set => PlayerPrefs.SetFloat(SeKey, Mathf.Clamp01(value));
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }
}
