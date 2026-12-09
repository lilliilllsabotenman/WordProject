using UnityEngine;
using UnityEditor;
using TMPro;

public class SentenceLayoutEditor : EditorWindow
{
    private SentenceLayoutData data;
    private int selectedIndex = -1;

    // ビュー状態
    private float zoom = 1f;
    private Vector2 panOffset = Vector2.zero;
    private bool isPanning;
    private Vector2 panStartMouse;
    private Vector2 panStartOffset;

    // カードドラッグ
    private bool isDragging;
    private Vector2 dragStart;
    private Vector2 originalPos;

    private readonly Vector2 origin = new Vector2(300f, 210f); // キャンバス内のデフォルト原点
    private const float CANVAS_HEIGHT = 420f;
    private const float PANEL_WIDTH   = 230f;

    [MenuItem("Window/Sentence Layout Editor")]
    public static void Open() => GetWindow<SentenceLayoutEditor>("Sentence Layout Editor");

    [UnityEditor.Callbacks.OnOpenAsset]
    public static bool OnOpenAsset(EntityId entityId, int line)
    {
        Object openedObject = EditorUtility.EntityIdToObject(entityId);

        SentenceLayoutData asset = openedObject as SentenceLayoutData;

        if (!asset) return false;

        SentenceLayoutEditor window = GetWindow<SentenceLayoutEditor>("Sentence Layout Editor");
        window.data = asset;    
        window.Repaint();
        return true; // Unity デフォルトの Inspector 表示をキャンセル
    }

    private void OnGUI()
    {
        DrawToolbar();

        if (data == null)
        {
            EditorGUILayout.HelpBox("SentenceLayoutData アセットをアサインしてください", MessageType.Info);
            return;
        }

        DrawFontSettingsRow();
        DrawAutoShrinkSettingsRow();

        EditorGUILayout.BeginHorizontal();
        DrawCanvas();
        DrawPanel();
        EditorGUILayout.EndHorizontal();
    }

    // ── ツールバー ──────────────────────────────────────

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        data = (SentenceLayoutData)EditorGUILayout.ObjectField(
            data, typeof(SentenceLayoutData), false, GUILayout.Width(200));

        if (data != null)
        {
            GUILayout.Label("Sprite:", EditorStyles.toolbarButton, GUILayout.Width(44));
            EditorGUI.BeginChangeCheck();
            data.sprite = (Sprite)EditorGUILayout.ObjectField(
                data.sprite, typeof(Sprite), false, GUILayout.Width(150));

            GUILayout.Label("Size:", EditorStyles.toolbarButton, GUILayout.Width(34));
            data.spriteSize = EditorGUILayout.Vector2Field(
                GUIContent.none, data.spriteSize, GUILayout.Width(120));

            GUILayout.Label("カード背景Prefab:", EditorStyles.toolbarButton, GUILayout.Width(100));
            data.cardBackgroundPrefab = (GameObject)EditorGUILayout.ObjectField(
                data.cardBackgroundPrefab, typeof(GameObject), false, GUILayout.Width(150));

            if (EditorGUI.EndChangeCheck()) { EditorUtility.SetDirty(data); Repaint(); }
        }

        GUILayout.FlexibleSpace();

        GUILayout.Label($"Zoom: {zoom:F2}x", EditorStyles.toolbarButton, GUILayout.Width(75));

        if (GUILayout.Button("リセット", EditorStyles.toolbarButton, GUILayout.Width(55)))
        {
            zoom = 1f;
            panOffset = Vector2.zero;
            Repaint();
        }

        if (GUILayout.Button("＋ 追加", EditorStyles.toolbarButton, GUILayout.Width(60)))
            AddEntry();

        GUI.enabled = selectedIndex >= 0 && data != null && selectedIndex < data.entries.Count;
        if (GUILayout.Button("削除", EditorStyles.toolbarButton, GUILayout.Width(50)))
            RemoveSelected();
        GUI.enabled = true;

        EditorGUILayout.EndHorizontal();
    }

    // ── 文字のデフォルト設定 ───────────────────────────
    private void DrawFontSettingsRow()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        EditorGUI.BeginChangeCheck();

        GUILayout.Label("全体倍率:", EditorStyles.toolbarButton, GUILayout.Width(50));
        data.layoutScale = EditorGUILayout.FloatField(data.layoutScale, GUILayout.Width(40));

        GUILayout.Label("Font Size:", EditorStyles.toolbarButton, GUILayout.Width(60));
        data.fontSize = EditorGUILayout.FloatField(data.fontSize, GUILayout.Width(40));

        GUILayout.Label("Color:", EditorStyles.toolbarButton, GUILayout.Width(44));
        data.fontColor = EditorGUILayout.ColorField(data.fontColor, GUILayout.Width(60));

        GUILayout.Label("Font Asset:", EditorStyles.toolbarButton, GUILayout.Width(72));
        data.fontAsset = (TMP_FontAsset)EditorGUILayout.ObjectField(
            data.fontAsset, typeof(TMP_FontAsset), false, GUILayout.Width(150));

        if (EditorGUI.EndChangeCheck())
        {
            EditorUtility.SetDirty(data);
            Repaint();
        }

        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();
    }

    // ── 文字数によるフォント自動縮小のグローバル設定 ─────
    private void DrawAutoShrinkSettingsRow()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        EditorGUI.BeginChangeCheck();

        GUILayout.Label("最小Font:", EditorStyles.toolbarButton, GUILayout.Width(56));
        data.minFontSize = EditorGUILayout.FloatField(data.minFontSize, GUILayout.Width(40));

        GUILayout.Label("最大サイズ維持〜文字:", EditorStyles.toolbarButton, GUILayout.Width(130));
        data.charsAtMaxFontSize = EditorGUILayout.IntField(data.charsAtMaxFontSize, GUILayout.Width(30));

        GUILayout.Label("最小サイズ到達〜文字:", EditorStyles.toolbarButton, GUILayout.Width(130));
        data.charsAtMinFontSize = EditorGUILayout.IntField(data.charsAtMinFontSize, GUILayout.Width(30));

        if (EditorGUI.EndChangeCheck())
        {
            EditorUtility.SetDirty(data);
            Repaint();
        }

        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();
    }

    // ── キャンバス ─────────────────────────────────────

    private void DrawCanvas()
    {
        Rect canvasRect = GUILayoutUtility.GetRect(
            GUIContent.none, GUIStyle.none,
            GUILayout.ExpandWidth(true), GUILayout.Height(CANVAS_HEIGHT));

        EditorGUI.DrawRect(canvasRect, new Color(0.13f, 0.13f, 0.13f));

        Event e = Event.current;

        HandleZoom(canvasRect, e);
        HandlePan(canvasRect, e);

        // スプライト中心 = origin + panOffset（キャンバス左上基点）
        Vector2 spriteCenter = canvasRect.position + origin + panOffset;

        DrawSprite(canvasRect, spriteCenter);

        if (data == null) return;

        HandleCanvasLeftClick(canvasRect, e);

        for (int i = 0; i < data.entries.Count; i++)
            DrawCard(spriteCenter, i, e);

        HandleCardDrag(e);

        // パン中はカーソルを手のひらに
        if (isPanning)
            EditorGUIUtility.AddCursorRect(canvasRect, MouseCursor.Pan);
    }

    // ズーム（スクロールホイール・マウス位置中心）
    private void HandleZoom(Rect canvasRect, Event e)
    {
        if (e.type != EventType.ScrollWheel || !canvasRect.Contains(e.mousePosition)) return;

        float newZoom = Mathf.Clamp(zoom * (e.delta.y > 0 ? 1f / 1.1f : 1.1f), 0.05f, 10f);
        float ratio   = newZoom / zoom;

        // マウス位置が変わらないよう panOffset を補正
        Vector2 mouseInCanvas = e.mousePosition - canvasRect.position;
        Vector2 oldCenter     = origin + panOffset;
        panOffset = mouseInCanvas - origin - (mouseInCanvas - oldCenter) * ratio;
        zoom      = newZoom;

        e.Use();
        Repaint();
    }

    // パン（右クリックドラッグ）
    private void HandlePan(Rect canvasRect, Event e)
    {
        if (e.type == EventType.MouseDown && e.button == 1 && canvasRect.Contains(e.mousePosition))
        {
            isPanning      = true;
            panStartMouse  = e.mousePosition;
            panStartOffset = panOffset;
            e.Use();
        }

        if (isPanning && e.type == EventType.MouseDrag && e.button == 1)
        {
            panOffset = panStartOffset + (e.mousePosition - panStartMouse);
            Repaint();
            e.Use();
        }

        if (e.type == EventType.MouseUp && e.button == 1)
            isPanning = false;
    }

    // ── スプライト描画 ─────────────────────────────────

    private void DrawSprite(Rect canvasRect, Vector2 center)
    {
        if (data?.sprite != null)
        {
            Texture2D tex  = data.sprite.texture;
            Rect rect = data.sprite.rect;
            Vector2 displaySize = (data.spriteSize != Vector2.zero ? data.spriteSize : rect.size) * data.layoutScale;
            float w  = displaySize.x * zoom;
            float h  = displaySize.y * zoom;
            Rect drawRect = new Rect(center.x - w * 0.5f, center.y - h * 0.5f, w, h);
            Rect uv = new Rect(
                rect.x / tex.width,  rect.y / tex.height,
                rect.width / tex.width, rect.height / tex.height);

            GUI.BeginClip(canvasRect);
            Rect local = new Rect(drawRect.x - canvasRect.x, drawRect.y - canvasRect.y, w, h);
            GUI.DrawTextureWithTexCoords(local, tex, uv);
            GUI.EndClip();
        }

        // 原点マーカー
        float cross = Mathf.Max(6f, 6f * zoom);
        EditorGUI.DrawRect(new Rect(center.x - cross, center.y - 1, cross * 2, 2), Color.cyan);
        EditorGUI.DrawRect(new Rect(center.x - 1, center.y - cross, 2, cross * 2), Color.cyan);

        if (data?.sprite == null)
            GUI.Label(new Rect(center.x + 10, center.y - 10, 180, 20),
                "← Sprite を割り当ててください",
                new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = Color.cyan } });
    }

    // ── カード描画 ─────────────────────────────────────

    private void DrawCard(Vector2 spriteCenter, int i, Event e)
    {
        CardLayoutEntry entry    = data.entries[i];
        Vector2 center   = spriteCenter + entry.position * data.layoutScale * zoom * new Vector2(1f, -1f);
        Vector2 cardSize = entry.size * data.layoutScale * zoom;
        Rect cardRect = new Rect(
            center.x - cardSize.x * 0.5f,
            center.y - cardSize.y * 0.5f,
            cardSize.x, cardSize.y);

        bool selected = i == selectedIndex;
        Color bg = entry.isSlot ? new Color(0.25f, 0.38f, 0.58f) : new Color(0.28f, 0.28f, 0.28f);
        if (selected) bg += new Color(0.15f, 0.15f, 0.15f);

        EditorGUI.DrawRect(cardRect, bg);
        DrawBorder(cardRect, selected ? Color.yellow : new Color(0.5f, 0.5f, 0.5f));

        string previewText = entry.isSlot
            ? (entry.previewWord != null ? entry.previewWord.DisplayText : string.Empty)
            : entry.displayText;

        float previewFontSize = entry.overrideFontSize
            ? entry.fontSizeOverride
            : WordCardView.ComputeFontSize(
                previewText?.Length ?? 0,
                data.fontSize,
                data.minFontSize,
                data.charsAtMaxFontSize,
                data.charsAtMinFontSize);

        int fontSize = Mathf.Max(6, Mathf.RoundToInt(previewFontSize * data.layoutScale * zoom));
        GUI.Label(cardRect,
            entry.isSlot ? $"[{previewText}]" : previewText,
            new GUIStyle(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleCenter,
                normal    = { textColor = Color.white },
                fontSize  = fontSize
            });

        if (e.type == EventType.MouseDown && e.button == 0 && cardRect.Contains(e.mousePosition))
        {
            selectedIndex = i;
            isDragging    = true;
            dragStart     = e.mousePosition;
            originalPos   = entry.position;
            e.Use();
        }
    }

    private void HandleCardDrag(Event e)
    {
        if (isDragging && e.type == EventType.MouseDrag && e.button == 0 && selectedIndex >= 0)
        {
            // マウスの移動量をズームで割ってワールド座標に変換
            Vector2 delta = e.mousePosition - dragStart;
            data.entries[selectedIndex].position = originalPos + new Vector2(delta.x, -delta.y) / (zoom * data.layoutScale);
            EditorUtility.SetDirty(data);
            Repaint();
            e.Use();
        }

        if (e.type == EventType.MouseUp && e.button == 0)
            isDragging = false;
    }

    private void HandleCanvasLeftClick(Rect canvasRect, Event e)
    {
        if (e.type == EventType.MouseDown && e.button == 0 && canvasRect.Contains(e.mousePosition))
            EditorApplication.delayCall += () => { if (!isDragging) { selectedIndex = -1; Repaint(); } };
    }

    // ── インスペクターパネル ────────────────────────────

    private void DrawPanel()
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(PANEL_WIDTH));
        GUILayout.Space(4);

        if (selectedIndex < 0 || data == null || selectedIndex >= data.entries.Count)
        {
            EditorGUILayout.LabelField("カードを選択してください", EditorStyles.centeredGreyMiniLabel);
            EditorGUILayout.EndVertical();
            return;
        }

        CardLayoutEntry entry = data.entries[selectedIndex];
        EditorGUI.BeginChangeCheck();

        EditorGUILayout.LabelField($"Card [{selectedIndex}]", EditorStyles.boldLabel);
        GUILayout.Space(4);

        entry.displayText = EditorGUILayout.TextField("テキスト", entry.displayText);
        entry.isSlot      = EditorGUILayout.Toggle("スロット", entry.isSlot);
        GUILayout.Space(4);
        entry.position    = EditorGUILayout.Vector2Field("位置（Sprite相対）", entry.position);
        entry.size        = EditorGUILayout.Vector2Field("サイズ", entry.size);
        GUILayout.Space(4);
        entry.spriteData  = (PlayerTextSpriteData)EditorGUILayout.ObjectField(
            "スプライトデータ", entry.spriteData, typeof(PlayerTextSpriteData), false);

        if (entry.isSlot)
        {
            GUILayout.Space(4);
            entry.previewWord = (WordAsset)EditorGUILayout.ObjectField(
                "プレビュー用単語(見た目確認のみ)", entry.previewWord, typeof(WordAsset), false);
        }

        GUILayout.Space(4);
        entry.overrideFontSize = EditorGUILayout.Toggle("フォントサイズ手動指定", entry.overrideFontSize);
        if (entry.overrideFontSize)
        {
            entry.fontSizeOverride = EditorGUILayout.FloatField("フォントサイズ", entry.fontSizeOverride);
        }

        if (entry.spriteData?.sprite != null)
        {
            GUILayout.Space(4);
            Texture2D preview = AssetPreview.GetAssetPreview(entry.spriteData.sprite);
            if (preview != null)
                GUILayout.Label(preview, GUILayout.Width(80), GUILayout.Height(80));
        }

        if (EditorGUI.EndChangeCheck())
        {
            EditorUtility.SetDirty(data);
            Repaint();
        }

        EditorGUILayout.EndVertical();
    }

    // ── ユーティリティ ─────────────────────────────────

    private void AddEntry()
    {
        if (data == null) return;
        Undo.RecordObject(data, "Add Card");
        data.entries.Add(new CardLayoutEntry { displayText = "新規", size = new Vector2(100f, 50f) });
        EditorUtility.SetDirty(data);
        selectedIndex = data.entries.Count - 1;
        Repaint();
    }

    private void RemoveSelected()
    {
        Undo.RecordObject(data, "Remove Card");
        data.entries.RemoveAt(selectedIndex);
        EditorUtility.SetDirty(data);
        selectedIndex = -1;
        Repaint();
    }

    private static void DrawBorder(Rect r, Color c)
    {
        EditorGUI.DrawRect(new Rect(r.x,        r.y,        r.width, 1),       c);
        EditorGUI.DrawRect(new Rect(r.x,        r.yMax - 1, r.width, 1),       c);
        EditorGUI.DrawRect(new Rect(r.x,        r.y,        1,       r.height), c);
        EditorGUI.DrawRect(new Rect(r.xMax - 1, r.y,        1,       r.height), c);
    }
}