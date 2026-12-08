using System;

public enum SentenceElementType
{
    FixedText,
    Slot
}

[Serializable]
public class SentenceSlotDefinition
{
    public WordAsset answer;
    public TextType acceptType;
}

[Serializable]
public class SentenceElement
{
    public SentenceElementType type;
    public string fixedText;

    // Current format
    public WordAsset slotDefinition;

    // Legacy format compatibility (old assets used slotDefinition.answer)
    public SentenceSlotDefinition legacySlotDefinition;

    public WordAsset GetSlotWord()
    {
        if (slotDefinition != null)
        {
            return slotDefinition;
        }

        return legacySlotDefinition != null
            ? legacySlotDefinition.answer
            : null;
    }

    public bool IsValidInputSlot()
    {
        return type == SentenceElementType.Slot && GetSlotWord() != null;
    }
}
