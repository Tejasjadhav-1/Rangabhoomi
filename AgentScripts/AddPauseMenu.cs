using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Rangabhoomi.UI;

public static class AddPauseMenu
{
    private static readonly Color DimOverlay = new Color(0.04f, 0.05f, 0.08f, 0.72f);
    private static readonly Color PanelSlate = Hex("#181C26");
    private static readonly Color PanelBorder = Hex("#2F374A");
    private static readonly Color AccentSaffron = Hex("#D97706");
    private static readonly Color AccentHover = Hex("#F59E0B");
    private static readonly Color AccentPressed = Hex("#B45309");
    private static readonly Color SecondaryBtn = Hex("#232836");
    private static readonly Color SecondaryHover = Hex("#32394D");
    private static readonly Color SecondaryPressed = Hex("#171B24");
    private static readonly Color TextPrimary = Hex("#F8F4EC");
    private static readonly Color TextSecondary = Hex("#A8B0C2");
    private static readonly Color TextAccent = Hex("#FBBF24");

    public static string Build()
    {
        string scenePath = "Assets/Scenes/SampleScene.unity";
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        // Remove any previous PauseCanvas if re-running
        var existing = GameObject.Find("PauseCanvas");
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }

        // Dedicated top-level PauseCanvas so existing HUD Canvas stays untouched
        var canvasGo = new GameObject("PauseCanvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        var controller = canvasGo.AddComponent<PauseMenuController>();

        // Fullscreen Dimmed Backdrop (inactive until paused)
        var pauseOverlay = CreatePanel("PauseOverlay", canvasGo.transform, DimOverlay, raycast: true);
        StretchFull(pauseOverlay.GetComponent<RectTransform>());

        // Centered Pause Card
        var card = CreatePanel("PausePanel", pauseOverlay.transform, PanelSlate, raycast: false);
        var cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(560f, 0f);

        var outline = card.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = PanelBorder;
        outline.effectDistance = new Vector2(2f, -2f);

        var shadow = card.AddComponent<UnityEngine.UI.Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
        shadow.effectDistance = new Vector2(0f, -12f);

        var layout = card.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.padding = new RectOffset(48, 48, 44, 40);
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var fitter = card.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        CreateTMP("PauseEyebrow", card.transform, "RANGABHOOMI", 16f, FontStyles.Bold, TextAccent, 22f, 5f);
        CreateTMP("PauseTitle", card.transform, "PAUSED", 46f, FontStyles.Bold, TextPrimary, 56f, 4f);

        var divider = CreatePanel("PauseDivider", card.transform, AccentSaffron, raycast: false);
        AddLayoutElement(divider, -1f, 3f);

        CreateSpacer("PauseSpacer", card.transform, 10f);

        var resumeBtn = CreateButton("ResumeButton", card.transform, "RESUME", AccentSaffron, AccentHover, AccentPressed, TextPrimary, 62f);
        var restartBtn = CreateButton("RestartButton", card.transform, "RESTART", SecondaryBtn, SecondaryHover, SecondaryPressed, TextPrimary, 56f);
        var mainMenuBtn = CreateButton("MainMenuButton", card.transform, "MAIN MENU", SecondaryBtn, SecondaryHover, SecondaryPressed, TextPrimary, 56f);
        var quitBtn = CreateButton("QuitButton", card.transform, "QUIT", SecondaryBtn, SecondaryHover, SecondaryPressed, TextSecondary, 56f);

        CreateSpacer("HintSpacer", card.transform, 6f);
        CreateTMP("PauseHint", card.transform, "Press ESC to resume", 16f, FontStyles.Normal, TextSecondary, 22f, 1f);

        pauseOverlay.SetActive(false);

        // Wire SerializedFields
        var so = new SerializedObject(controller);
        so.FindProperty("startScreenSceneName").stringValue = "StartScreen";
        so.FindProperty("pausePanel").objectReferenceValue = pauseOverlay;
        so.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
        so.FindProperty("restartButton").objectReferenceValue = restartBtn;
        so.FindProperty("mainMenuButton").objectReferenceValue = mainMenuBtn;
        so.FindProperty("quitButton").objectReferenceValue = quitBtn;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.SaveAssets();
        return "Added PauseCanvas to " + scenePath;
    }

    private static void CreateSpacer(string name, Transform parent, float height)
    {
        var spacer = new GameObject(name);
        spacer.transform.SetParent(parent, false);
        spacer.AddComponent<RectTransform>();
        AddLayoutElement(spacer, -1f, height);
    }

    private static GameObject CreatePanel(string name, Transform parent, Color color, bool raycast)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        var img = go.AddComponent<UnityEngine.UI.Image>();
        img.color = color;
        img.raycastTarget = raycast;
        return go;
    }

    private static TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float fontSize, FontStyles style, Color color, float height, float charSpacing)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, height);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.characterSpacing = charSpacing;
        tmp.raycastTarget = false;
        AddLayoutElement(go, -1f, height);
        return tmp;
    }

    private static UnityEngine.UI.Button CreateButton(string name, Transform parent, string label, Color normal, Color hover, Color pressed, Color textColor, float height)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, height);

        var img = go.AddComponent<UnityEngine.UI.Image>();
        img.color = Color.white;
        img.raycastTarget = true;

        var btn = go.AddComponent<UnityEngine.UI.Button>();
        btn.targetGraphic = img;
        btn.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
        btn.colors = new UnityEngine.UI.ColorBlock
        {
            normalColor = normal,
            highlightedColor = hover,
            selectedColor = hover,
            pressedColor = pressed,
            disabledColor = new Color(normal.r, normal.g, normal.b, 0.4f),
            colorMultiplier = 1f,
            fadeDuration = 0.12f
        };

        var outline = go.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.08f);
        outline.effectDistance = new Vector2(1f, -1f);

        AddLayoutElement(go, -1f, height);

        var textGo = new GameObject("Label");
        textGo.transform.SetParent(go.transform, false);
        StretchFull(textGo.AddComponent<RectTransform>());

        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 22f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.characterSpacing = 3f;
        tmp.raycastTarget = false;

        return btn;
    }

    private static void AddLayoutElement(GameObject go, float preferredWidth, float preferredHeight)
    {
        var rt = go.GetComponent<RectTransform>();
        if (rt != null && preferredHeight >= 0f)
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, preferredHeight);

        var le = go.AddComponent<UnityEngine.UI.LayoutElement>();
        if (preferredWidth >= 0f) le.preferredWidth = preferredWidth;
        if (preferredHeight >= 0f)
        {
            le.minHeight = preferredHeight;
            le.preferredHeight = preferredHeight;
        }
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static Color Hex(string hex, float alpha = 1f)
    {
        if (ColorUtility.TryParseHtmlString(hex, out Color c))
        {
            c.a = alpha;
            return c;
        }
        return new Color(1f, 1f, 1f, alpha);
    }
}
