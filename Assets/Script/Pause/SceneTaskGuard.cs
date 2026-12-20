using System;
using UnityEngine.SceneManagement;

/// <summary>
/// 毎フレーム待機する非同期処理(Task.Yieldループ)を、開始時のシーンが切り替わったら打ち切るための補助。
/// 一時停止メニューの「スタートに戻る」で会話・演出の途中にシーンを抜けたとき、
/// 前のシーンの処理が新しいシーンのクリックで進んだり、破棄済みオブジェクトを触ったりするのを防ぐ。
/// </summary>
public static class SceneTaskGuard
{
    public static int CurrentSceneHandle => SceneManager.GetActiveScene().handle;

    public static void ThrowIfSceneChanged(int startSceneHandle)
    {
        if (CurrentSceneHandle != startSceneHandle)
        {
            throw new OperationCanceledException("待機中にシーンが切り替わったため中断しました。");
        }
    }
}
