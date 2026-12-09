using UnityEngine;
using System;

public class TextScaleAnimation : MonoBehaviour
{
    [SerializeField, Label("拡縮の幅")]
    private float amplitude = 0.2f;

    [SerializeField, Label("拡縮の速さ")]
    private float speed = 3f;

    private Vector3 baseScale;
    private SpriteRenderer spriteRenderer;

    private float elapsedTime = 0f;
    private float limitTime = 0f;
    private bool isRunning = false;

    private event Action IsTimeUp;

    private void Awake()
    {
        spriteRenderer = this.GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
    }

    private void Update()
    {
        if(!isRunning) return;

        elapsedTime += Time.deltaTime;

        float scale = 1f + (elapsedTime * speed) * amplitude;
        transform.localScale = baseScale * scale;

        if(elapsedTime >= limitTime)
        {
            // 状態を変えてから通知する(通知先で例外・再初期化が起きても1回きりを保つ)
            isRunning = false;
            IsTimeUp?.Invoke();
        }
    }

    // 制限時間のカウントと拡大を止める(正解確定後に時間切れ扱いにならないようにする)
    public void StopTimer()
    {
        isRunning = false;
    }

    public void isFinished()
    {
        this.gameObject.SetActive(false);
    }

    public void InitializeEnemyText(EnemyData data, Action action)
    {
        if(spriteRenderer == null) return;
        transform.localScale = baseScale;
        spriteRenderer.sprite = data.enemyText;
        elapsedTime = 0;
        limitTime = data.limitTime;
        isRunning = true;

        IsTimeUp += action;
    }
}