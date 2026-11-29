using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Rangabhoomi.UI;

public static class BuildStartScreen
{
    private static readonly Color BgObsidian = Hex("#0F1117");
    private static readonly Color PanelSlate = Hex("#181C26");
    private static readonly Color RowSlate = Hex("#1F2432");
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
        if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
        {
            TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh();
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Camera
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = BgObsidian;
        camGo.AddComponent<AudioListener>();

        // EventSystem (Input System package only)
        var eventGo = new GameObject("EventSystem");
        eventGo.AddComponent<EventSystem>();
        eventGo.AddComponent<InputSystemUIInputModule>();

        // Canvas
        var canvasGo = new GameObject("StartScreenCanvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        var controller = canvasGo.AddComponent<StartScreenController>();

        // Fullscreen Backdrop
        var backdrop = CreatePanel("Backdrop", canvasGo.transform, BgObsidian, raycast: false);
        StretchFull(backdrop.GetComponent<RectTransform>());

        // Top & Bottom Accent Bars
        CreateEdgeBar("TopAccentLine", backdrop.transform, true, AccentSaffron, 6f);
        CreateEdgeBar("BottomAccentLine", backdrop.transform, false, PanelBorder, 4f);

        // Main Menu Card
        var mainMenuPanel = CreatePanel("MainMenuPanel", canvasGo.transform, PanelSlate, raycast: false);
        var mainRt = mainMenuPanel.GetComponent<RectTransform>();
        mainRt.anchorMin = new Vector2(0.5f, 0.5f);
        mainRt.anchorMax = new Vector2(0.5f, 0.5f);
        mainRt.pivot = new Vector2(0.5f, 0.5f);
        mainRt.sizeDelta = new Vector2(660f, 0f);

        var mainOutline = mainMenuPanel.AddComponent<UnityEngine.UI.Outline>();
        mainOutline.effectColor = PanelBorder;
        mainOutline.effectDistance = new Vector2(2f, -2f);

        var mainShadow = mainMenuPanel.AddComponent<UnityEngine.UI.Shadow>();
        mainShadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
        mainShadow.effectDistance = new Vector2(0f, -12f);

        var mainLayout = mainMenuPanel.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        mainLayout.padding = new RectOffset(56, 56, 52, 40);
        mainLayout.spacing = 16f;
        mainLayout.childAlignment = TextAnchor.UpperCenter;
        mainLayout.childControlWidth = true;
        mainLayout.childControlHeight = true;
        mainLayout.childForceExpandWidth = true;
        mainLayout.childForceExpandHeight = false;

        var mainFitter = mainMenuPanel.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        mainFitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        mainFitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        // Eyebrow & Title
        CreateTMP("EyebrowText", mainMenuPanel.transform, "ENTER THE ARENA", 18f, FontStyles.Bold, TextAccent, 26f, 6f);
        CreateTMP("TitleText", mainMenuPanel.transform, "RANGABHOOMI", 62f, FontStyles.Bold, TextPrimary, 78f, 2f);

        // Crisp 3px Divider
        var divider = CreatePanel("Divider", mainMenuPanel.transform, AccentSaffron, raycast: false);
        AddLayoutElement(divider, -1f, 3f);

        // Spacer
        CreateSpacer("ButtonSpacer", mainMenuPanel.transform, 12f);

        // Buttons
        var playBtn = CreateButton("PlayButton", mainMenuPanel.transform, "PLAY", AccentSaffron, AccentHover, AccentPressed, TextPrimary, 68f);
        var controlsBtn = CreateButton("ControlsButton", mainMenuPanel.transform, "CONTROLS", SecondaryBtn, SecondaryHover, SecondaryPressed, TextPrimary, 60f);
        var quitBtn = CreateButton("QuitButton", mainMenuPanel.transform, "QUIT", SecondaryBtn, SecondaryHover, SecondaryPressed, TextSecondary, 60f);

        // Spacer & Footer
        CreateSpacer("FooterSpacer", mainMenuPanel.transform, 8f);
        CreateTMP("FooterText", mainMenuPanel.transform, "v0.1  •  Unity 6", 16f, FontStyles.Normal, TextSecondary, 24f, 1f);

        // Controls Overlay Panel
        var controlsPanel = CreatePanel("ControlsPanel", canvasGo.transform, PanelSlate, raycast: true);
        var ctrlRt = controlsPanel.GetComponent<RectTransform>();
        ctrlRt.anchorMin = new Vector2(0.5f, 0.5f);
        ctrlRt.anchorMax = new Vector2(0.5f, 0.5f);
        ctrlRt.pivot = new Vector2(0.5f, 0.5f);
        ctrlRt.sizeDelta = new Vector2(660f, 0f);

        var ctrlOutline = controlsPanel.AddComponent<UnityEngine.UI.Outline>();
        ctrlOutline.effectColor = PanelBorder;
        ctrlOutline.effectDistance = new Vector2(2f, -2f);

        var ctrlShadow = controlsPanel.AddComponent<UnityEngine.UI.Shadow>();
        ctrlShadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
        ctrlShadow.effectDistance = new Vector2(0f, -12f);

        var ctrlLayout = controlsPanel.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        ctrlLayout.padding = new RectOffset(56, 56, 48, 44);
        ctrlLayout.spacing = 12f;
        ctrlLayout.childAlignment = TextAnchor.UpperCenter;
        ctrlLayout.childControlWidth = true;
        ctrlLayout.childControlHeight = true;
        ctrlLayout.childForceExpandWidth = true;
        ctrlLayout.childForceExpandHeight = false;

        var ctrlFitter = controlsPanel.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        ctrlFitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        ctrlFitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        CreateTMP("ControlsTitle", controlsPanel.transform, "CONTROLS", 36f, FontStyles.Bold, TextAccent, 46f, 4f);
        var ctrlDivider = CreatePanel("ControlsDivider", controlsPanel.transform, AccentSaffron, raycast: false);
        AddLayoutElement(ctrlDivider, -1f, 3f);
        CreateSpacer("ControlsSpacerTop", controlsPanel.transform, 8f);

        CreateControlRow(controlsPanel.transform, "WASD", "Move");
        CreateControlRow(controlsPanel.transform, "Mouse", "Aim / Look");
        CreateControlRow(controlsPanel.transform, "Left Click", "Draw & Fire Bow");
        CreateControlRow(controlsPanel.transform, "Space", "Jump");
        CreateControlRow(controlsPanel.transform, "Shift", "Sprint");

        CreateSpacer("ControlsSpacerBottom", controlsPanel.transform, 14f);
        var backBtn = CreateButton("BackButton", controlsPanel.transform, "BACK", AccentSaffron, AccentHover, AccentPressed, TextPrimary, 60f);

        controlsPanel.SetActive(false);

        // Wire SerializedFields
        var so = new SerializedObject(controller);
        so.FindProperty("gameplaySceneName").stringValue = "SampleScene";
        so.FindProperty("mainMenuPanel").objectReferenceValue = mainMenuPanel;
        so.FindProperty("controlsPanel").objectReferenceValue = controlsPanel;
        so.FindProperty("playButton").objectReferenceValue = playBtn;
        so.FindProperty("controlsButton").objectReferenceValue = controlsBtn;
        so.FindProperty("quitButton").objectReferenceValue = quitBtn;
        so.FindProperty("closeControlsButton").objectReferenceValue = backBtn;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Save Scene
        string scenePath = "Assets/Scenes/StartScreen.unity";
        Directory.CreateDirectory(Path.GetDirectoryName(scenePath));
        EditorSceneManager.SaveScene(scene, scenePath);

        // Update Build Settings: StartScreen (0), SampleScene (1)
        var buildScenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene("Assets/Scenes/StartScreen.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true)
        };
        EditorBuildSettings.scenes = buildScenes.ToArray();

        AssetDatabase.SaveAssets();
        return "Built " + scenePath + " and updated EditorBuildSettings.";
    }

    private static void CreateEdgeBar(string name, Transform parent, bool top, Color color, float height)
    {
        var bar = CreatePanel(name, parent, color, raycast: false);
        var rt = bar.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, top ? 1f : 0f);
        rt.anchorMax = new Vector2(1f, top ? 1f : 0f);
        rt.pivot = new Vector2(0.5f, top ? 1f : 0f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, height);
    }

    private static void CreateControlRow(Transform parent, string keyText, string actionText)
    {
        var row = CreatePanel("Row_" + keyText, parent, RowSlate, raycast: false);
        AddLayoutElement(row, -1f, 48f);

        var hlg = row.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(20, 20, 8, 8);
        hlg.spacing = 16f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        var keyTmp = CreateTMP("Key", row.transform, keyText, 20f, FontStyles.Bold, TextAccent, 32f, 1f);
        keyTmp.alignment = TextAlignmentOptions.MidlineLeft;
        var keyLe = keyTmp.GetComponent<UnityEngine.UI.LayoutElement>();
        keyLe.preferredWidth = 180f;

        var actionTmp = CreateTMP("Action", row.transform, actionText, 20f, FontStyles.Normal, TextPrimary, 32f, 0f);
        actionTmp.alignment = TextAlignmentOptions.MidlineRight;
        var actionLe = actionTmp.GetComponent<UnityEngine.UI.LayoutElement>();
        actionLe.flexibleWidth = 1f;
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
        var cb = new UnityEngine.UI.ColorBlock
        {
            normalColor = normal,
            highlightedColor = hover,
            selectedColor = hover,
            pressedColor = pressed,
            disabledColor = new Color(normal.r, normal.g, normal.b, 0.4f),
            colorMultiplier = 1f,
            fadeDuration = 0.12f
        };
        btn.colors = cb;

        var outline = go.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.08f);
        outline.effectDistance = new Vector2(1f, -1f);

        AddLayoutElement(go, -1f, height);

        var textGo = new GameObject("Label");
        textGo.transform.SetParent(go.transform, false);
        var textRt = textGo.AddComponent<RectTransform>();
        StretchFull(textRt);

        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 24f;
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
        {
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, preferredHeight);
        }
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
