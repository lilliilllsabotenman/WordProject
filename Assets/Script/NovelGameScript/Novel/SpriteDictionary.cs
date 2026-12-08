using UnityEngine;
using System.Collections.Generic;
using System;

namespace NovelGameDialogue
{
    // Dictionary for resolving sprites by CharacterKey or CharacterId.
    public class SpriteDictionary
    {
        public Dictionary<CharacterKey, Dictionary<string, Sprite>> CharacterSpriteByKey =
            new Dictionary<CharacterKey, Dictionary<string, Sprite>>();

        public Dictionary<string, Dictionary<string, Sprite>> CharacterSpriteById =
            new Dictionary<string, Dictionary<string, Sprite>>(StringComparer.OrdinalIgnoreCase);

        private static string NormalizeKey(string key)
        {
            return string.IsNullOrWhiteSpace(key) ? string.Empty : key.Trim();
        }

        public void Allocation(List<SpriteData> data)
        {
            foreach (SpriteData sp in data)
            {
                if (sp == null || sp.CharacterKey == null)
                {
                    continue;
                }

                string characterId = NormalizeKey(sp.CharacterKey.CharacterId);
                string stateKey = NormalizeKey(sp.KeyEnum);

                if (stateKey.Length == 0 || sp.CharactorSprite == null)
                {
                    continue;
                }

                if (!CharacterSpriteByKey.TryGetValue(sp.CharacterKey, out Dictionary<string, Sprite> keyDict))
                {
                    keyDict = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
                    CharacterSpriteByKey[sp.CharacterKey] = keyDict;
                }
                keyDict[stateKey] = sp.CharactorSprite;

                if (characterId.Length > 0)
                {
                    if (!CharacterSpriteById.TryGetValue(characterId, out Dictionary<string, Sprite> idDict))
                    {
                        idDict = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
                        CharacterSpriteById[characterId] = idDict;
                    }
                    idDict[stateKey] = sp.CharactorSprite;
                }
            }
        }
    }
}
