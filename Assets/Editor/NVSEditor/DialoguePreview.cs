// Editor/NVSEditor/DialoguePreview.cs
using System.Collections.Generic;
using NovelGameDialogue;
using UnityEngine;
using UnityEngine.UIElements;

namespace NVSEditor
{
    // 会話ノード(NovelGameSettings引数)の下に、会話タイプ・行数・先頭のセリフを表示する。
    // 実行時と同じDialogueCSVLoaderで読むので、実際に表示される内容がそのまま見える。
    public class DialoguePreview : VisualElement
    {
        private const int MaxPreviewLength = 40;

        private readonly Label _label;

        public DialoguePreview()
        {
            style.paddingLeft = 6;
            style.paddingRight = 6;
            style.paddingBottom = 4;

            _label = new Label();
            _label.style.whiteSpace = WhiteSpace.Normal;
            _label.style.maxWidth = 260;
            _label.style.color = new Color(0.75f, 0.75f, 0.75f);
            Add(_label);
        }

        public void SetSettings(NovelGameSettings settings)
        {
            _label.text = BuildText(settings);
        }

        private static string BuildText(NovelGameSettings settings)
        {
            if (settings == null) return "(会話データ未選択)";
            if (settings.DialogueCSV == null) return $"{settings.dialogueType} / CSV未設定";

            List<DialogueData> lines = DialogueCSVLoader.LoadCSV(settings.DialogueCSV, null);
            string header = $"{settings.dialogueType} / {settings.DialogueCSV.name} / {lines.Count}行";
            if (lines.Count == 0) return header;

            DialogueData first = lines[0];
            string firstLine = $"{first.CharacterId}: {first.Dialogue}";
            if (firstLine.Length > MaxPreviewLength) firstLine = firstLine.Substring(0, MaxPreviewLength) + "…";

            return header + "\n「" + firstLine + "」";
        }
    }
}
