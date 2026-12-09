using UnityEngine;
using UnityEngine.UI;

public static class CampaignLevelMenu
{
    private static readonly Color Background = new(.035f, .048f, .095f);
    private static readonly Color Card = new(.11f, .15f, .24f);
    private static readonly Color TextColor = new(.96f, .96f, .99f);
    private static readonly Color Accent = new(.99f, .79f, .46f);

    public static void Build(LevelSelectController controller)
    {
        var catalog = CampaignCatalog.Current;
        if (catalog == null || catalog.Count == 0) return;

        foreach (var legacyCanvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (legacyCanvas.gameObject.scene != controller.gameObject.scene) continue;
            legacyCanvas.enabled = false;
            if (legacyCanvas.TryGetComponent<GraphicRaycaster>(out var raycaster))
                raycaster.enabled = false;
        }

        var root = new GameObject("Campaign Menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        var full = root.GetComponent<RectTransform>();
        Panel(full, "Background", Vector2.zero, Vector2.one, Background).raycastTarget = false;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Label(full, font, "Chọn chiến trường", 64, TextColor, .07f, .82f, .93f, .93f, FontStyle.Bold);

        float gap = .022f;
        float cardWidth = (.86f - gap * (catalog.Count - 1)) / catalog.Count;
        for (int i = 0; i < catalog.Count; i++)
        {
            var stage = catalog.GetStage(i);
            int index = i;
            float left = .07f + (cardWidth + gap) * i;
            var image = Panel(full, stage.displayName, new Vector2(left, .2f), new Vector2(left + cardWidth, .77f), Card);
            RectTransform rect = image.rectTransform;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.24f, 1.25f, 1.36f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.73f, .8f, 1f);
            button.colors = colors;
#if UNITY_EDITOR
            if (!Application.isPlaying)
                UnityEditor.Events.UnityEventTools.AddIntPersistentListener(button.onClick, controller.OnLevelClicked, index);
            else
#endif
                button.onClick.AddListener(() => controller.OnLevelClicked(index));

            var artwork = Panel(rect, "Map preview", new Vector2(.035f, .42f), new Vector2(.965f, .965f), Color.white);
            artwork.sprite = stage.battlefield;
            artwork.preserveAspect = true;
            artwork.raycastTarget = false;
            Label(rect, font, stage.displayName, 34, TextColor, .06f, .27f, .94f, .43f, FontStyle.Bold);
            Label(rect, font, $"Boss  {stage.boss?.zombieName}", 24, Accent, .06f, .14f, .94f, .27f);
            Label(rect, font, $"{stage.bigWaves.Count} đợt  •  {stage.sunData.startingSun} sun", 21,
                TextColor, .06f, .045f, .94f, .15f);
        }
    }

    private static Image Panel(RectTransform parent, string name, Vector2 min, Vector2 max, Color color)
    {
        var node = new GameObject(name, typeof(RectTransform), typeof(Image));
        var image = node.GetComponent<Image>();
        Place(image.rectTransform, parent, min, max);
        image.color = color;
        return image;
    }

    private static void Label(RectTransform parent, Font font, string value, int size, Color color,
        float left, float bottom, float right, float top, FontStyle style = FontStyle.Normal)
    {
        var node = new GameObject(value, typeof(RectTransform), typeof(Text));
        var text = node.GetComponent<Text>();
        Place(text.rectTransform, parent, new Vector2(left, bottom), new Vector2(right, top));
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleLeft;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 14;
        text.resizeTextMaxSize = size;
        text.raycastTarget = false;
    }

    private static void Place(RectTransform node, RectTransform parent, Vector2 min, Vector2 max)
    {
        node.SetParent(parent, false);
        node.anchorMin = min;
        node.anchorMax = max;
        node.offsetMin = Vector2.zero;
        node.offsetMax = Vector2.zero;
    }
}
