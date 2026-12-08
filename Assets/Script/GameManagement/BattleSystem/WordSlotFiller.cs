using System.Collections.Generic;

/// <summary>
/// はめ込み役：配置役から受け取ったスロットカード参照に、出現順でWordAssetをはめ込む。
/// </summary>
public class WordSlotFiller
{
    private List<WordCardView> slotCards = new();
    private int nextIndex;

    public void Initialize(List<WordCardView> slotCards)
    {
        this.slotCards = slotCards;
        nextIndex = 0;
        UpdateNextSlotHighlight();
    }

    public void AddWord(WordAsset word)
    {
        if (nextIndex >= slotCards.Count) return;

        slotCards[nextIndex].SetWord(word);
        nextIndex++;
        UpdateNextSlotHighlight();
    }

    // 次に単語が入るスロットの枠だけ点滅させる(全部埋まったらどれも点滅させない)。
    private void UpdateNextSlotHighlight()
    {
        for (int i = 0; i < slotCards.Count; i++)
        {
            slotCards[i].SetNextSlotHighlight(i == nextIndex);
        }
    }
}
