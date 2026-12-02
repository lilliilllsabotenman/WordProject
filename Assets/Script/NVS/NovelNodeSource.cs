// Script/NVS/NovelNodeSource.cs
using System.Threading.Tasks;
using UnityEngine;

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

    [VisualScriptingAction(DisplayName = "会話を再生", Category = CategoryDialogue)]
    public Task PlayDialogue(NovelGameSettings dialogue)
    {
        return _manager.PlayAsync(dialogue);
    }

    #endregion

    #region 演出

    [VisualScriptingAction(DisplayName = "アニメーションを再生", Category = CategoryEffect)]
    public Task PlayAnimation(NovelAnimationSettings animation)
    {
        return _manager.PlayAnimationAsync(animation);
    }

    #endregion

    #region サウンド

    // 完了を待たずに次のノードへ進む(BGMを鳴らしたまま会話を続けるため)。
    [VisualScriptingAction(DisplayName = "サウンドを再生", Category = CategorySound)]
    public void PlaySound(SoundData sound)
    {
        _manager.PlaySound(sound);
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
