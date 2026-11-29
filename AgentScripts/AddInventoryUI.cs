using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Rangabhoomi.Inventory;

public static class AddInventoryUI
{
    private static readonly Color DimOverlay = new Color(0.04f, 0.05f, 0.08f, 0.72f);
    private static readonly Color PanelSlate = Hex("#181C26");
    private static readonly Color PanelBorder = Hex("#2F374A");
    private static readonly Color DetailsBg = Hex("#11141C");
    private static readonly Color AccentSaffron = Hex("#D97706");
    private static readonly Color AccentHover = Hex("#F59E0B");
    private static readonly Color AccentPressed = Hex("#B45309");
    private static readonly Color TextPrimary = Hex("#F8F4EC");
    private static readonly Color TextSecondary = Hex("#A8B0C2");
    private static readonly Color TextAccent = Hex("#FBBF24");

    public static string Build()
    {
        var items = CreateSampleItems();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        AddToScene("Assets/Scenes/SampleScene.unity", items);
        AddToScene("Assets/Scenes/TestLevel.unity", items);

        AssetDatabase.SaveAssets();
        return "Added InventoryCanvas (16 slots + 4 sample items) to SampleScene.unity and TestLevel.unity.";
    }

    private static List<(string path, int qty)> CreateSampleItems()
    {
        string folder = "Assets/_Project/Data/Items";
        Directory.CreateDirectory(folder);

        string bowPath = folder + "/DhanushBow.asset";
        string arrowPath = folder + "/FireArrows.asset";
        string herbPath = folder + "/HealingHerb.asset";
        string quiverPath = folder + "/IronQuiver.asset";

        CreateOrLoadItem(bowPath, "Dhanush Bow",
            "Sacred recurve bow forged for the arena.", ItemCategory.Weapon, Hex("#D97706"), "BOW", false, 1);

        CreateOrLoadItem(arrowPath, "Fire Arrows",
            "Blazing arrows that deal bonus fire damage.", ItemCategory.Ammo, Hex("#EF4444"), "FIR", true, 30);

        CreateOrLoadItem(herbPath, "Sanjeevani Herb",
            "Restores 35 health when consumed.", ItemCategory.Consumable, Hex("#10B981"), "HRB", true, 10);

        CreateOrLoadItem(quiverPath, "Iron Quiver",
            "Reinforced quiver that increases arrow capacity.", ItemCategory.Material, Hex("#60A5FA"), "QVR", false, 1);

        return new List<(string, int)>
        {
            (bowPath, 1),
            (arrowPath, 12),
            (herbPath, 3),
            (quiverPath, 1)
        };
    }

    private static InventoryItemData CreateOrLoadItem(
        string path, string itemName, string desc, ItemCategory category,
        Color badgeColor, string shortCode, bool stackable, int maxStack)
    {
        var asset = AssetDatabase.LoadAssetAtPath<InventoryItemData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<InventoryItemData>();
            AssetDatabase.CreateAsset(asset, path);
        }
        asset.itemName = itemName;
        asset.description = desc;
        asset.category = category;
        asset.badgeColor = badgeColor;
        asset.shortCode = shortCode;
        asset.isStackable = stackable;
        asset.maxStack = maxStack;
        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static void AddToScene(string scenePath, List<(string path, int qty)> sampleItems)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        var existing = GameObject.Find("InventoryCanvas");
        if (existing != null) Object.DestroyImmediate(existing);

        var canvasGo = new GameObject("InventoryCanvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;

        var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        var invSystem = canvasGo.AddComponent<InventorySystem>();
        var controller = canvasGo.AddComponent<InventoryUIController>();

        // Fullscreen Dimmed Overlay
        var overlay = CreatePanel("InventoryOverlay", canvasGo.transform, DimOverlay, raycast: true);
        StretchFull(overlay.GetComponent<RectTransform>());

        // Main Inventory Card
        var card = CreatePanel("InventoryPanel", overlay.transform, PanelSlate, raycast: false);
        var cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(620f, 0f);

        var outline = card.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = PanelBorder;
        outline.effectDistance = new Vector2(2f, -2f);

        var shadow = card.AddComponent<UnityEngine.UI.Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
        shadow.effectDistance = new Vector2(0f, -12f);

        var cardLayout = card.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        cardLayout.padding = new RectOffset(36, 36, 32, 32);
        cardLayout.spacing = 16f;
        cardLayout.childControlWidth = true;
        cardLayout.childControlHeight = true;
        cardLayout.childForceExpandWidth = true;
        cardLayout.childForceExpandHeight = false;

        var fitter = card.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        // Header Row
        var header = new GameObject("Header");
        header.transform.SetParent(card.transform, false);
        header.AddComponent<RectTransform>();
        AddLayoutElement(header, -1f, 44f);
        var headerLayout = header.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        headerLayout.childControlWidth = true;
        headerLayout.childControlHeight = true;
        headerLayout.childForceExpandWidth = false;
        headerLayout.childForceExpandHeight = true;

        var titleTmp = CreateTMP("InventoryTitle", header.transform, "INVENTORY", 32f, FontStyles.Bold, TextPrimary, 44f, 4f);
        titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
        titleTmp.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;

        var closeBtn = CreateCloseButton(header.transform);

        // Divider
        var divider = CreatePanel("Divider", card.transform, AccentSaffron, raycast: false);
        AddLayoutElement(divider, -1f, 3f);

        // 4x4 Slot Grid
        var gridGo = new GameObject("SlotGrid");
        gridGo.transform.SetParent(card.transform, false);
        gridGo.AddComponent<RectTransform>();
        AddLayoutElement(gridGo, 548f, 548f);

        var grid = gridGo.AddComponent<UnityEngine.UI.GridLayoutGroup>();
        grid.cellSize = new Vector2(124f, 124f);
        grid.spacing = new Vector2(16f, 16f);
        grid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.MiddleCenter;

        var slotUIs = new List<InventorySlotUI>();
        for (int i = 0; i < 16; i++)
        {
            slotUIs.Add(CreateSlot(i, gridGo.transform));
        }

        // Item Details Footer
        var detailsBox = CreatePanel("ItemDetailsBox", card.transform, DetailsBg, raycast: false);
        AddLayoutElement(detailsBox, -1f, 92f);
        var detailsOutline = detailsBox.AddComponent<UnityEngine.UI.Outline>();
        detailsOutline.effectColor = PanelBorder;
        detailsOutline.effectDistance = new Vector2(1f, -1f);

        var detailsLayout = detailsBox.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        detailsLayout.padding = new RectOffset(18, 18, 12, 12);
        detailsLayout.spacing = 4f;
        detailsLayout.childControlWidth = true;
        detailsLayout.childControlHeight = true;
        detailsLayout.childForceExpandWidth = true;
        detailsLayout.childForceExpandHeight = false;

        var itemNameTmp = CreateTMP("ItemNameText", detailsBox.transform, "SELECT OR DRAG AN ITEM", 20f, FontStyles.Bold, TextAccent, 28f, 1f);
        itemNameTmp.alignment = TextAlignmentOptions.MidlineLeft;

        var itemDescTmp = CreateTMP("ItemDetailsText", detailsBox.transform, "Click a slot then click another to move/swap, or drag & drop.", 16f, FontStyles.Normal, TextSecondary, 36f, 0f);
        itemDescTmp.alignment = TextAlignmentOptions.TopLeft;

        // Hint Footer
        CreateTMP("InventoryHint", card.transform, "Press I or TAB to close", 15f, FontStyles.Normal, TextSecondary, 22f, 1f);

        // Drag Ghost Icon (child of overlay so it renders above grid)
        var dragGhost = CreatePanel("DragGhost", overlay.transform, AccentSaffron, raycast: false);
        var ghostRt = dragGhost.GetComponent<RectTransform>();
        ghostRt.sizeDelta = new Vector2(84f, 84f);
        var ghostTmp = CreateTMP("GhostCode", dragGhost.transform, "ITM", 20f, FontStyles.Bold, TextPrimary, 84f, 2f);
        StretchFull(ghostTmp.GetComponent<RectTransform>());
        dragGhost.SetActive(false);

        overlay.SetActive(false);

        // Seed InventorySystem slots directly
        for (int i = 0; i < sampleItems.Count; i++)
        {
            var loadedItem = AssetDatabase.LoadAssetAtPath<InventoryItemData>(sampleItems[i].path);
            invSystem.AddItem(loadedItem, sampleItems[i].qty);
        }
        EditorUtility.SetDirty(invSystem);

        // Wire InventoryUIController
        var ctrlSo = new SerializedObject(controller);
        ctrlSo.FindProperty("inventorySystem").objectReferenceValue = invSystem;
        ctrlSo.FindProperty("inventoryOverlay").objectReferenceValue = overlay;
        ctrlSo.FindProperty("closeButton").objectReferenceValue = closeBtn;
        ctrlSo.FindProperty("itemNameText").objectReferenceValue = itemNameTmp;
        ctrlSo.FindProperty("itemDetailsText").objectReferenceValue = itemDescTmp;
        ctrlSo.FindProperty("dragGhostImage").objectReferenceValue = dragGhost.GetComponent<UnityEngine.UI.Image>();
        ctrlSo.FindProperty("dragGhostText").objectReferenceValue = ghostTmp;
        var uiListProp = ctrlSo.FindProperty("slotUIs");
        uiListProp.arraySize = slotUIs.Count;
        for (int i = 0; i < slotUIs.Count; i++)
        {
            uiListProp.GetArrayElementAtIndex(i).objectReferenceValue = slotUIs[i];
        }
        ctrlSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, scenePath);
    }

    private static InventorySlotUI CreateSlot(int index, Transform parent)
    {
        var slotGo = CreatePanel("Slot_" + index, parent, Hex("#1C202B"), raycast: true);
        var outline = slotGo.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = PanelBorder;
        outline.effectDistance = new Vector2(2f, -2f);

        var slotUi = slotGo.AddComponent<InventorySlotUI>();

        // Center Icon Badge
        var badgeGo = CreatePanel("IconBadge", slotGo.transform, AccentSaffron, raycast: false);
        var badgeRt = badgeGo.GetComponent<RectTransform>();
        badgeRt.anchorMin = new Vector2(0.5f, 0.5f);
        badgeRt.anchorMax = new Vector2(0.5f, 0.5f);
        badgeRt.pivot = new Vector2(0.5f, 0.5f);
        badgeRt.sizeDelta = new Vector2(64f, 64f);

        var codeTmp = CreateTMP("ShortCode", badgeGo.transform, "ITM", 18f, FontStyles.Bold, TextPrimary, 64f, 1f);
        StretchFull(codeTmp.GetComponent<RectTransform>());

        // Quantity Badge (bottom-right)
        var qtyGo = new GameObject("QuantityText");
        qtyGo.transform.SetParent(slotGo.transform, false);
        var qtyRt = qtyGo.AddComponent<RectTransform>();
        qtyRt.anchorMin = new Vector2(1f, 0f);
        qtyRt.anchorMax = new Vector2(1f, 0f);
        qtyRt.pivot = new Vector2(1f, 0f);
        qtyRt.anchoredPosition = new Vector2(-8f, 6f);
        qtyRt.sizeDelta = new Vector2(48f, 26f);
        var qtyTmp = qtyGo.AddComponent<TextMeshProUGUI>();
        qtyTmp.text = "1";
        qtyTmp.fontSize = 18f;
        qtyTmp.fontStyle = FontStyles.Bold;
        qtyTmp.color = TextPrimary;
        qtyTmp.alignment = TextAlignmentOptions.BottomRight;
        qtyTmp.raycastTarget = false;

        var so = new SerializedObject(slotUi);
        so.FindProperty("backgroundImage").objectReferenceValue = slotGo.GetComponent<UnityEngine.UI.Image>();
        so.FindProperty("iconBadgeImage").objectReferenceValue = badgeGo.GetComponent<UnityEngine.UI.Image>();
        so.FindProperty("shortCodeText").objectReferenceValue = codeTmp;
        so.FindProperty("quantityText").objectReferenceValue = qtyTmp;
        so.FindProperty("selectionOutline").objectReferenceValue = outline;
        so.ApplyModifiedPropertiesWithoutUndo();

        return slotUi;
    }

    private static UnityEngine.UI.Button CreateCloseButton(Transform parent)
    {
        var go = new GameObject("CloseButton");
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        AddLayoutElement(go, 44f, 44f);

        var img = go.AddComponent<UnityEngine.UI.Image>();
        img.color = Color.white;
        img.raycastTarget = true;

        var btn = go.AddComponent<UnityEngine.UI.Button>();
        btn.targetGraphic = img;
        btn.colors = new UnityEngine.UI.ColorBlock
        {
            normalColor = Hex("#232836"),
            highlightedColor = AccentHover,
            selectedColor = AccentHover,
            pressedColor = AccentPressed,
            colorMultiplier = 1f,
            fadeDuration = 0.12f
        };

        var tmp = CreateTMP("X", go.transform, "X", 20f, FontStyles.Bold, TextPrimary, 44f, 0f);
        StretchFull(tmp.GetComponent<RectTransform>());
        return btn;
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
