using UnityEngine;
using System.Collections.Generic;
using System;

namespace NovelGameDialogue
{
    public static class DialogueDataValidator
    {
        private static bool IsNarrationMarker(string characterId, string stateKey)
        {
            if (stateKey.Equals("none", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return characterId.Equals("narration", StringComparison.OrdinalIgnoreCase)
                || characterId.Equals("naration", StringComparison.OrdinalIgnoreCase);
        }

        public static void Validate(List<DialogueData> dialogue, SpriteDictionary spriteDict)
        {
            foreach (DialogueData d in dialogue)
            {
                string characterId = string.IsNullOrWhiteSpace(d.CharacterId) ? string.Empty : d.CharacterId.Trim();
                string stateKey = string.IsNullOrWhiteSpace(d.State) ? string.Empty : d.State.Trim();

                // Narration lines can legitimately omit sprite resolution.
                if (characterId.Length == 0 || stateKey.Length == 0 || IsNarrationMarker(characterId, stateKey))
                {
                    continue;
                }

                bool found = false;

                if (d.CharacterKey != null
                    && spriteDict.CharacterSpriteByKey.TryGetValue(d.CharacterKey, out Dictionary<string, Sprite> keyDict)
                    && keyDict.ContainsKey(stateKey))
                {
                    found = true;
                }

                if (!found
                    && characterId.Length > 0
                    && spriteDict.CharacterSpriteById.TryGetValue(characterId, out Dictionary<string, Sprite> idDict)
                    && idDict.ContainsKey(stateKey))
                {
                    found = true;
                }

                if (!found)
                {
                    Debug.LogWarning($"Sprite not found: {d.CharacterId} / {d.State}");
                }
            }
        }
    }
}
