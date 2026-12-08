using UnityEngine;

public enum TextType
{
    Noun,
    Verb,
    Particle
}

[CreateAssetMenu(menuName = "Sentence/WordAsset")]
public class WordAsset : ScriptableObject
{
    [Header("Display text shown in UI")]
    [SerializeField] private string displayText;

    [Header("Grammar type")]
    [SerializeField] private TextType textType;

    public string DisplayText => displayText;
    public TextType Type => textType;
}
