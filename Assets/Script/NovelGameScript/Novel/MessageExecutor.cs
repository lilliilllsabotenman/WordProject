using UnityEngine;
using TMPro;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;

namespace NovelGameDialogue
{
    public class MessageExecutor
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

        private readonly SpriteDictionary characterSprite;
        private readonly Dictionary<CharacterKey, CharacterSpriteRenderer> characterRegistry;
        private readonly Dictionary<string, CharacterSpriteRenderer> characterRegistryById;
        private readonly CharacterKeyDatabase characterKeyDatabase;

        // 早送り中かどうかをNovelEventManager側からSetSkipで明示的に制御する。
        public bool IsSkip { get; private set; }

        public void SetSkip(bool isSkip)
        {
            IsSkip = isSkip;
        }

        public MessageExecutor(
            SpriteDictionary spriteDictionary,
            Dictionary<CharacterKey, CharacterSpriteRenderer> registry,
            CharacterKeyDatabase characterKeyDatabase = null)
        {
            characterSprite = spriteDictionary;
            characterRegistry = registry;
            characterRegistryById = BuildCharacterRegistryById(registry);
            this.characterKeyDatabase = characterKeyDatabase;
        }

        private static Dictionary<string, CharacterSpriteRenderer> BuildCharacterRegistryById(
            Dictionary<CharacterKey, CharacterSpriteRenderer> registry)
        {
            Dictionary<string, CharacterSpriteRenderer> byId = new Dictionary<string, CharacterSpriteRenderer>(StringComparer.OrdinalIgnoreCase);
            if (registry == null)
            {
                return byId;
            }

            foreach (KeyValuePair<CharacterKey, CharacterSpriteRenderer> pair in registry)
            {
                CharacterKey key = pair.Key;
                CharacterSpriteRenderer renderer = pair.Value;
                if (key == null || renderer == null)
                {
                    continue;
                }

                string characterId = string.IsNullOrWhiteSpace(key.CharacterId) ? string.Empty : key.CharacterId.Trim();
                if (characterId.Length == 0)
                {
                    continue;
                }

                byId[characterId] = renderer;
            }

            return byId;
        }

        public async Task StartDialogueAsync(TextDialogueOption optionData, List<DialogueData> gameData, CancellationToken cancellationToken = default)
        {
            DialogueDataValidator.Validate(gameData, characterSprite);
            await ShowDialogueSequenceAsync(optionData, gameData, cancellationToken);
        }

        public async Task ShowDialogueSequenceAsync(TextDialogueOption optionData, List<DialogueData> data, CancellationToken cancellationToken = default)
        {
            foreach (DialogueData d in data)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                string characterId = string.IsNullOrWhiteSpace(d.CharacterId) ? string.Empty : d.CharacterId.Trim();
                string stateKey = string.IsNullOrWhiteSpace(d.State) ? string.Empty : d.State.Trim();
                bool requiresSpriteUpdate =
                    characterId.Length > 0 &&
                    stateKey.Length > 0 &&
                    !IsNarrationMarker(characterId, stateKey);

                CharacterSpriteRenderer character = null;
                if (requiresSpriteUpdate
                    && d.CharacterKey != null
                    && characterRegistry.TryGetValue(d.CharacterKey, out CharacterSpriteRenderer rendererByKey)
                    && rendererByKey != null)
                {
                    character = rendererByKey;
                }

                if (requiresSpriteUpdate
                    && character == null
                    && characterRegistryById.TryGetValue(characterId, out CharacterSpriteRenderer rendererById)
                    && rendererById != null)
                {
                    character = rendererById;
                }

                Sprite resolvedSprite = null;
                if (requiresSpriteUpdate
                    && d.CharacterKey != null
                    && characterSprite.CharacterSpriteByKey.TryGetValue(d.CharacterKey, out Dictionary<string, Sprite> keyDict)
                    && TryResolveSprite(keyDict, stateKey, characterId, out Sprite spriteByKey))
                {
                    resolvedSprite = spriteByKey;
                }
                else if (requiresSpriteUpdate
                    && characterSprite.CharacterSpriteById.TryGetValue(characterId, out Dictionary<string, Sprite> idDict)
                    && TryResolveSprite(idDict, stateKey, characterId, out Sprite spriteById))
                {
                    resolvedSprite = spriteById;
                }

                if (requiresSpriteUpdate && character != null && resolvedSprite != null)
                {
                    character.Visible = true;
                    character.Sprite = resolvedSprite;
                }
                else if (requiresSpriteUpdate)
                {
                    Debug.LogWarning($"Sprite update skipped: id={d.CharacterId}, state={d.State}, renderer={(character != null)}, sprite={(resolvedSprite != null)}");
                }

                if (optionData.dialogueText != null && !optionData.dialogueText.gameObject.activeInHierarchy)
                {
                    optionData.dialogueText.gameObject.SetActive(true);


                    Transform parent = optionData.dialogueText.transform.parent;

                    if (parent != null)
                    {
                        parent.gameObject.SetActive(true);
                    }
                }

                if (optionData.CharacterText != null && !optionData.CharacterText.gameObject.activeSelf)
                {
                    optionData.CharacterText.gameObject.SetActive(true);
                }

                string line = d.Dialogue;

                if (optionData.dialogueText != null)
                {
                    optionData.dialogueText.text = string.Empty;
                }

                if (optionData.CharacterText != null)
                {
                    optionData.CharacterText.text = ResolveDisplayName(d.CharacterKey, characterId, d.CharacterId);
                }

                foreach (char c in line)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        break;
                    }

                    if (optionData.dialogueText != null)
                    {
                        optionData.dialogueText.text += c;
                    }

                    await WaitForSecondsScaledAsync(optionData.typingSpeed);
                }

                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                await Task.Yield();

                if (!IsSkip)
                {
                    await WaitUntilAsync(() =>
                        (Input.GetMouseButton(0) && !PauseManager.IsGameInputBlocked)
                        || IsSkip
                        || cancellationToken.IsCancellationRequested);
                    await WaitUntilAsync(() => !Input.GetMouseButton(0) || cancellationToken.IsCancellationRequested);
                }

                if (character != null)
                {
                    character.Sprite = null;
                    character.Visible = false;


                }
            }

            if (optionData.dialogueText != null)
            {
                optionData.dialogueText.text = string.Empty;
                optionData.dialogueText.gameObject.SetActive(false);
              
                Transform parent = optionData.dialogueText.transform.parent;    
                Canvas  canvas = parent.gameObject.GetComponent<Canvas>();

                if(parent != null && canvas == null)
                {
                    parent.gameObject.SetActive(false);
                }
            }

            if (optionData.CharacterText != null)
            {
                optionData.CharacterText.text = string.Empty;
                optionData.CharacterText.gameObject.SetActive(false);
            }
        }

        // CharacterKey(スプライト解決結果)が無い/名前未設定でも、データベースから直接名前を引く。
        private string ResolveDisplayName(CharacterKey key, string characterId, string fallbackId)
        {
            if (key != null && !string.IsNullOrWhiteSpace(key.DisplayName))
            {
                return key.DisplayName;
            }

            if (characterKeyDatabase != null)
            {
                CharacterKey fromDatabase = characterKeyDatabase.Get(characterId);
                if (fromDatabase != null && !string.IsNullOrWhiteSpace(fromDatabase.DisplayName))
                {
                    return fromDatabase.DisplayName;
                }
            }

            return fallbackId;
        }

        private static bool TryResolveSprite(
            Dictionary<string, Sprite> spriteMap,
            string stateKey,
            string characterId,
            out Sprite sprite)
        {
            sprite = null;
            if (spriteMap == null || spriteMap.Count == 0)
            {
                return false;
            }

            if (spriteMap.TryGetValue(stateKey, out sprite))
            {
                return true;
            }

            // Compatibility fallback for existing data where KeyEnum is characterId.
            if (!string.IsNullOrWhiteSpace(characterId) && spriteMap.TryGetValue(characterId, out sprite))
            {
                return true;
            }

            // Common default aliases.
            if (spriteMap.TryGetValue("normal", out sprite))
            {
                return true;
            }

            if (spriteMap.TryGetValue("default", out sprite))
            {
                return true;
            }

            // Last resort: if only one sprite exists, use it.
            if (spriteMap.Count == 1)
            {
                foreach (KeyValuePair<string, Sprite> pair in spriteMap)
                {
                    sprite = pair.Value;
                    return sprite != null;
                }
            }

            return false;
        }

        private static async Task WaitForSecondsScaledAsync(float seconds)
        {
            if (seconds <= 0f)
            {
                await Task.Yield();
                return;
            }

            float elapsed = 0f;
            while (elapsed < seconds)
            {
                await Task.Yield();
                elapsed += Time.deltaTime;
            }
        }

        public static async Task WaitUntilAsync(Func<bool> predicate)
        {
            int startSceneHandle = SceneTaskGuard.CurrentSceneHandle;

            while (!predicate())
            {
                await Task.Yield();
                SceneTaskGuard.ThrowIfSceneChanged(startSceneHandle);
            }
        }
    }
}