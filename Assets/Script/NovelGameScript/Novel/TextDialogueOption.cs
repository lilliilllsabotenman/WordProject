using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System;

namespace NovelGameDialogue
{
    [System.Serializable]
    public class TextDialogueOption
    {
        [NonSerialized] public TextMeshProUGUI CharacterText;
        [NonSerialized] public TextMeshProUGUI dialogueText;

        [Header("テキストの更新スピード")]
        [Range(0, 0.5f)] public float typingSpeed;

        [Header("キャラクターのデータ")]
        public List<CharacterSpriteList> Character;

        // シーン間で永続するため、遷移前に破棄済みの参照を持ち越さないようクリアする。
        public void Clear()
        {
            CharacterText = null;
            dialogueText = null;
        }
    }
}
