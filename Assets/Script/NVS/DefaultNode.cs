// Script/NVS/DefaultNode.cs
using UnityEngine;

// ノードエディタで標準的に使える汎用アクション/ゲッター群。
// GameObjectにアタッチしてTargetTypeとして選択する想定。
public class DefaultNode : INodeActionSource
{
    // カテゴリ名(右クリックメニューの第1階層)。派生クラスのHideNodeCategoriesからも参照する。
    public const string CategoryMath = "計算";
    public const string CategoryCompare = "比較";
    public const string CategoryPhysics = "物理";
    public const string CategoryAnimator = "Animator";
    public const string CategoryObject = "オブジェクト";
    public const string CategoryTime = "時間";
    public const string CategoryDebug = "デバッグ";
    public const string CategoryBranch = "分岐";
    public const string CategoryConvert = "変換";
    public const string CategoryTest = "テスト";

    public GameObject Owner { get; }

    public DefaultNode(GameObject obj)
    {
        Owner = obj;
    }

    #region Math

    [VisualScriptingGetter(DisplayName = "+", Category = CategoryMath)]
    public float Add(float a, float b) => a + b;

    [VisualScriptingGetter(DisplayName = "-", Category = CategoryMath)]
    public float Subtract(float a, float b) => a - b;

    [VisualScriptingGetter(DisplayName = "×", Category = CategoryMath)]
    public float Multiply(float a, float b) => a * b;

    [VisualScriptingGetter(DisplayName = "÷", Category = CategoryMath)]
    public float Divide(float a, float b) => a / b;

    [VisualScriptingGetter(DisplayName = "絶対値", Category = CategoryMath)]
    public float Abs([Label("値")] float f) => Mathf.Abs(f);

    [VisualScriptingGetter(DisplayName = "範囲内に収める", Category = CategoryMath)]
    public float Clamp([Label("値")] float value, [Label("最小")] float min, [Label("最大")] float max) => Mathf.Clamp(value, min, max);

    [VisualScriptingGetter(DisplayName = "0〜1に収める", Category = CategoryMath)]
    public float Clamp01([Label("値")] float value) => Mathf.Clamp01(value);

    [VisualScriptingGetter(DisplayName = "線形補間", Category = CategoryMath)]
    public float Lerp([Label("開始")] float a, [Label("終了")] float b, [Label("割合")] float t) => Mathf.Lerp(a, b, t);

    [VisualScriptingGetter(DisplayName = "補間率を求める", Category = CategoryMath)]
    public float InverseLerp([Label("開始")] float a, [Label("終了")] float b, [Label("値")] float value) => Mathf.InverseLerp(a, b, value);

    [VisualScriptingGetter(DisplayName = "小さい方", Category = CategoryMath)]
    public float Min(float a, float b) => Mathf.Min(a, b);

    [VisualScriptingGetter(DisplayName = "大きい方", Category = CategoryMath)]
    public float Max(float a, float b) => Mathf.Max(a, b);

    [VisualScriptingGetter(DisplayName = "四捨五入", Category = CategoryMath)]
    public float Round([Label("値")] float f) => Mathf.Round(f);

    [VisualScriptingGetter(DisplayName = "切り捨て", Category = CategoryMath)]
    public float Floor([Label("値")] float f) => Mathf.Floor(f);

    [VisualScriptingGetter(DisplayName = "切り上げ", Category = CategoryMath)]
    public float Ceil([Label("値")] float f) => Mathf.Ceil(f);

    [VisualScriptingGetter(DisplayName = "平方根", Category = CategoryMath)]
    public float Sqrt([Label("値")] float f) => Mathf.Sqrt(f);

    [VisualScriptingGetter(DisplayName = "べき乗", Category = CategoryMath)]
    public float Pow([Label("値")] float f, [Label("指数")] float p) => Mathf.Pow(f, p);

    [VisualScriptingGetter(DisplayName = "符号", Category = CategoryMath)]
    public float Sign([Label("値")] float f) => Mathf.Sign(f);

    [VisualScriptingGetter(DisplayName = "値に近づける", Category = CategoryMath)]
    public float MoveTowards([Label("現在値")] float current, [Label("目標値")] float target, [Label("最大変化量")] float maxDelta) => Mathf.MoveTowards(current, target, maxDelta);

    [VisualScriptingGetter(DisplayName = "==", Category = CategoryCompare)]
    public bool Equal(float a, float b) => a == b;

    [VisualScriptingGetter(DisplayName = "!=", Category = CategoryCompare)]
    public bool NotEqual(float a, float b) => a != b;

    [VisualScriptingGetter(DisplayName = ">", Category = CategoryCompare)]
    public bool Greater(float a, float b) => a > b;

    [VisualScriptingGetter(DisplayName = ">=", Category = CategoryCompare)]
    public bool GreaterOrEqual(float a, float b) => a >= b;

    [VisualScriptingGetter(DisplayName = "<", Category = CategoryCompare)]
    public bool Less(float a, float b) => a < b;

    [VisualScriptingGetter(DisplayName = "<=", Category = CategoryCompare)]
    public bool LessOrEqual(float a, float b) => a <= b;

    #endregion

    #region RigidBody

    [VisualScriptingGetter(DisplayName = "Rigidbody取得", Category = CategoryPhysics)]
    public Rigidbody GetRigidBody([Label("オブジェクト")] GameObject go) => go.GetComponent<Rigidbody>();


    [VisualScriptingGetter(DisplayName = "速さ取得", Category = CategoryPhysics)]
    public float GetSpeed(Rigidbody rb) => rb.linearVelocity.magnitude;

    #endregion

    #region Collision

    [VisualScriptingGetter(DisplayName = "接地判定", Category = CategoryPhysics)]
    public bool IsGrounded([Label("オブジェクト")] GameObject go, [Label("レイの長さ")] float rayDistance) => Physics.Raycast(go.transform.position, Vector3.down, rayDistance);

    #endregion

    #region Animator

    [VisualScriptingGetter(DisplayName = "Animator取得", Category = CategoryAnimator)]
    public Animator GetAnimator([Label("オブジェクト")] GameObject go) => go.GetComponent<Animator>();

    [VisualScriptingAction(DisplayName = "アニメーションパラメーター(Float)を設定", Category = CategoryAnimator)]
    public void SetFloat([Label("Animator")] Animator animator, [Label("パラメーター名")] string name, [Label("値")] float value) => animator.SetFloat(name, value);

    [VisualScriptingAction(DisplayName = "アニメーションパラメーター(Int)を設定", Category = CategoryAnimator)]
    public void SetInteger([Label("Animator")] Animator animator, [Label("パラメーター名")] string name, [Label("値")] int value) => animator.SetInteger(name, value);

    [VisualScriptingAction(DisplayName = "アニメーションパラメーター(Bool)を設定", Category = CategoryAnimator)]
    public void SetBool([Label("Animator")] Animator animator, [Label("パラメーター名")] string name, [Label("値")] bool value) => animator.SetBool(name, value);

    [VisualScriptingAction(DisplayName = "アニメーションパラメーター(Trigger)を実行", Category = CategoryAnimator)]
    public void SetTrigger([Label("Animator")] Animator animator, [Label("パラメーター名")] string name) => animator.SetTrigger(name);

    #endregion

    #region GameObject

    [VisualScriptingGetter(DisplayName = "名前で検索", Category = CategoryObject)]
    public GameObject Find([Label("名前")] string name) => GameObject.Find(name);

    [VisualScriptingGetter(DisplayName = "タグで検索", Category = CategoryObject)]
    public GameObject FindWithTag([Label("タグ")] string tag) => GameObject.FindWithTag(tag);

    #endregion

    #region Time

    [VisualScriptingGetter(DisplayName = "経過時間(1フレーム)", Category = CategoryTime)]
    public float DeltaTime() => Time.deltaTime;

    #endregion

    #region Debug

    [VisualScriptingAction(DisplayName = "ログ出力", Category = CategoryDebug)]
    public void _Debug([Label("メッセージ")] string Value) => Debug.Log(Value);

    #endregion

    #region Condition

    [VisualScriptingCondition(DisplayName = "もし〜なら", Category = CategoryBranch)]
    public ConditionParameter IF([Label("条件")] bool condition)
    {
        if(condition) return ConditionParameter.True;
        else return ConditionParameter.False;
    }

    #endregion

    #region Convert

    [VisualScriptingGetter(DisplayName = "数値→文字列", Category = CategoryConvert)]
    public string FloatToString([Label("値")] float value) => value.ToString();

    [VisualScriptingGetter(DisplayName = "整数→文字列", Category = CategoryConvert)]
    public string IntToString([Label("値")] int value) => value.ToString();

    [VisualScriptingGetter(DisplayName = "真偽値→文字列", Category = CategoryConvert)]
    public string BoolToString([Label("値")] bool value) => value.ToString();

    #endregion

    #region Test(引数シリアライズ・非同期の動作確認用)

    // アセット参照: ObjectFieldが出て、選んだアセットが保存・実行時に渡るか
    [VisualScriptingAction(DisplayName = "[Test] TextAsset", Category = CategoryTest)]
    public void TestTextAsset(TextAsset text)
    {
        Debug.Log(text != null ? $"[Test] TextAsset: {text.name}\n{text.text}" : "[Test] TextAsset: null");
    }

    [VisualScriptingAction(DisplayName = "[Test] AudioClip", Category = CategoryTest)]
    public void TestAudioClip(AudioClip clip)
    {
        Debug.Log(clip != null ? $"[Test] AudioClip: {clip.name} ({clip.length:F2}秒)" : "[Test] AudioClip: null");
    }

    [VisualScriptingAction(DisplayName = "[Test] AnimationClip", Category = CategoryTest)]
    public void TestAnimationClip(AnimationClip clip)
    {
        Debug.Log(clip != null ? $"[Test] AnimationClip: {clip.name} ({clip.length:F2}秒)" : "[Test] AnimationClip: null");
    }

    // シーン上のオブジェクト: 保管庫からは選べない想定(選べてしまう場合は要対応)
    [VisualScriptingAction(DisplayName = "[Test] GameObject", Category = CategoryTest)]
    public void TestGameObject(GameObject go)
    {
        Debug.Log(go != null ? $"[Test] GameObject: {go.name}" : "[Test] GameObject: null");
    }

    // 構造体・参照型の値: 専用の欄が出て、値が保存されるか
    [VisualScriptingAction(DisplayName = "[Test] Vector3", Category = CategoryTest)]
    public void TestVector3(Vector3 value)
    {
        Debug.Log($"[Test] Vector3: {value}");
    }

    [VisualScriptingAction(DisplayName = "[Test] Color", Category = CategoryTest)]
    public void TestColor(Color value)
    {
        Debug.Log($"[Test] Color: {value}");
    }

    [VisualScriptingAction(DisplayName = "[Test] AnimationCurve", Category = CategoryTest)]
    public void TestAnimationCurve(AnimationCurve curve)
    {
        Debug.Log(curve != null ? $"[Test] AnimationCurve: キー{curve.length}個, t=0.5 → {curve.Evaluate(0.5f)}" : "[Test] AnimationCurve: null");
    }

    // 基本型をまとめて: 文字列方式からの置き換えで値が崩れないか
    [VisualScriptingAction(DisplayName = "[Test] 基本型", Category = CategoryTest)]
    public void TestPrimitives(int i, float f, bool b, string s)
    {
        Debug.Log($"[Test] int={i}, float={f}, bool={b}, string=\"{s}\"");
    }

    // Unityが保存できない型: 欄の代わりに「未対応の型」と表示されるか
    [VisualScriptingAction(DisplayName = "[Test] 未対応の型", Category = CategoryTest)]
    public void TestUnsupported(System.Collections.Generic.Dictionary<string, int> dict)
    {
        Debug.Log(dict != null ? $"[Test] Dictionary: {dict.Count}件" : "[Test] Dictionary: null(想定どおり)");
    }

    // 非同期: 実行機が完了まで待ってから次のノードへ進むか
    [VisualScriptingAction(DisplayName = "[Test] 待機", Category = CategoryTest)]
    public async System.Threading.Tasks.Task TestWait(float seconds)
    {
        Debug.Log($"[Test] 待機開始: {seconds}秒");
        await Awaitable.WaitForSecondsAsync(seconds);
        Debug.Log("[Test] 待機終了");
    }

    // 非同期で値を返す: Task<T>の結果が後続ノードの配線から受け取れるか
    [VisualScriptingAction(DisplayName = "[Test] 待機して値を返す", Category = CategoryTest)]
    public async System.Threading.Tasks.Task<string> TestWaitAndReturn(float seconds, string message)
    {
        await Awaitable.WaitForSecondsAsync(seconds);
        return $"{message}({seconds}秒後)";
    }

    #endregion
}
