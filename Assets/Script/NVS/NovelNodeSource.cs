// Script/NVS/NovelNodeSource.cs
using System;
using System.Threading.Tasks;
using NovelGameDialogue;
using UnityEngine;

// この引数は会話CSV。Novel Event Editorで入力欄の下に中身のプレビューを出す。
[AttributeUsage(AttributeTargets.Parameter)]
public class DialogueCsvAttribute : Attribute
{
}

// float引数の範囲。Novel Event Editorで入力欄をスライダーにする([Range]は引数に付けられないため)。
[AttributeUsage(AttributeTargets.Parameter)]
public class ParamRangeAttribute : Attribute
{
    public float Min { get; }
    public float Max { get; }

    public ParamRangeAttribute(float min, float max)
    {
        Min = min;
        Max = max;
    }
}

// ノベルゲーム用のノード候補。Novel Event EditorのTargetにこのクラスを選ぶと使える。
// 実行時はNovelEventManagerが自分自身を渡して生成し、各ノードはNovelEventManagerの再生処理を呼ぶ。
// DefaultNodeを継承しているので計算・比較・分岐などの汎用ノードもそのまま使える
// (ノベルでは使わない物理・Animator・テスト用のカテゴリはメニューから隠す)。
[HideNodeCategories(DefaultNode.CategoryPhysics, DefaultNode.CategoryAnimator, DefaultNode.CategoryTest)]
public class NovelNodeSource : DefaultNode
{
    public const string CategoryDialogue = "会話";
    public const string CategoryEffect = "演出";
    public const string CategorySound = "サウンド";
    public const string CategoryFlow = "進行";

    private readonly NovelEventManager _manager;

    public NovelNodeSource(NovelEventManager manager) : base(manager.gameObject)
    {
        _manager = manager;
    }

    #region 会話

    // 会話・演出・サウンドの設定はノード自身が持つ(SOのアセットを作って差す必要はない)。
    // 引数の既定値は、ノードを新しく置いたときの入力欄の初期値になる。

    [VisualScriptingAction(DisplayName = "会話を再生", Category = CategoryDialogue)]
    public Task PlayDialogue(DialogueType dialogueType, [DialogueCsv] TextAsset dialogueCSV, Color textColor)
    {
        return _manager.PlayAsync(dialogueType, dialogueCSV, textColor);
    }

    #endregion

    #region 演出

    [VisualScriptingAction(DisplayName = "アニメーションを再生", Category = CategoryEffect)]
    public Task PlayAnimation(AnimationKey animationKey, AnimationClip animationClip, bool preserveFinalState = true)
    {
        return _manager.PlayAnimationAsync(animationKey, animationClip, preserveFinalState);
    }

    #endregion

    #region サウンド

    // 完了を待たずに次のノードへ進む(BGMを鳴らしたまま会話を続けるため)。
    [VisualScriptingAction(DisplayName = "サウンドを再生", Category = CategorySound)]
    public void PlaySound(SoundType type, AudioClip audioClip, [ParamRange(0f, 1f)] float volume = 1f, float fadeDuration = 1f, float delay = 0f)
    {
        _manager.PlaySound(type, audioClip, volume, fadeDuration, delay);
    }

    #endregion

    #region 進行

    [VisualScriptingAction(DisplayName = "待機(秒)", Category = CategoryFlow)]
    public async Task Wait(float seconds)
    {
        if (seconds <= 0f) return;
        await Awaitable.WaitForSecondsAsync(seconds);
    }

    [VisualScriptingAction(DisplayName = "シーン遷移", Category = CategoryFlow)]
    public void LoadScene(string sceneName)
    {
        _manager.LoadScene(sceneName);
    }

    #endregion

    #region 分岐

    // TODO: フラグの保存先(ゲーム全体で共有するフラグ管理)がまだ無いため、常にFalseへ進む。
    [VisualScriptingCondition(DisplayName = "フラグで分岐", Category = CategoryBranch)]
    public ConditionParameter BranchByFlag(string flagName)
    {
        Debug.LogWarning($"NovelNodeSource: 「フラグで分岐」は未実装です(flag={flagName})。Falseへ進みます。");
        return ConditionParameter.False;
    }

    #endregion
}
