using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 設定画面のBGM/SE音量スライダー。値はSoundVolumeSettingsへ反映し、画面を離れるときに保存する。
/// </summary>
public class VolumeSettingView : MonoBehaviour
{
    [Header("BGM音量")]
    [SerializeField, Label("BGMスライダー")] private Slider bgmSlider;
    [SerializeField, Label("BGMの数値表示")] private TextMeshProUGUI bgmValueText;

    [Header("SE音量")]
    [SerializeField, Label("SEスライダー")] private Slider seSlider;
    [SerializeField, Label("SEの数値表示")] private TextMeshProUGUI seValueText;

    private void Start()
    {
        bgmSlider.SetValueWithoutNotify(SoundVolumeSettings.BgmVolume);
        seSlider.SetValueWithoutNotify(SoundVolumeSettings.SeVolume);
        ShowValue(bgmValueText, bgmSlider.value);
        ShowValue(seValueText, seSlider.value);

        bgmSlider.onValueChanged.AddListener(OnBgmChanged);
        seSlider.onValueChanged.AddListener(OnSeChanged);
    }

    private void OnDisable()
    {
        SoundVolumeSettings.Save();
    }

    private void OnBgmChanged(float value)
    {
        SoundVolumeSettings.BgmVolume = value;
        ShowValue(bgmValueText, value);
    }

    private void OnSeChanged(float value)
    {
        SoundVolumeSettings.SeVolume = value;
        ShowValue(seValueText, value);
    }

    private static void ShowValue(TextMeshProUGUI text, float value)
    {
        if (text != null) text.text = Mathf.RoundToInt(value * 100f).ToString();
    }
}
