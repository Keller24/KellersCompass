using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KellersCompass;

/// <summary>
/// The strip itself. All marks are laid out once on a long tape, and turning only slides that tape behind a mask, so a
/// frame costs one position change and, when the whole degree changes, one short text with its dark edge.
/// </summary>
internal sealed class CompassStrip
{
    private const float StripHeight = 26f;
    private const float BearingHeight = 20f;
    private const int TickStep = 5;
    private const int LabelStep = 15;

    private static readonly Color Plain = new(0.86f, 0.87f, 0.84f, 1f);
    private static readonly Color Dim = new(0.86f, 0.87f, 0.84f, 0.55f);
    private static readonly Color Accent = new(0.95f, 0.72f, 0.32f, 1f);

    private static readonly Color Edge = new(0f, 0f, 0f, 0.5f);

    private static TMP_FontAsset _font;

    private readonly GameObject _root;
    private readonly Canvas _canvas;
    private readonly RectTransform _tape;
    private readonly TextMeshProUGUI[] _bearing;
    private readonly Texture2D _shadeTexture;
    private readonly float _perDegree;
    private float _shownX = float.NaN;
    private int _shownBearing = -1;
    private bool _visible = true;

    public bool Alive => _root != null;

    public CompassStrip()
    {
        float width = Plugin.Width.Value;
        int span = Plugin.Degrees.Value;
        bool top = Plugin.Edge.Value == ScreenEdge.Top;
        _perDegree = width / span;

        _root = new GameObject("KellersCompass");
        Object.DontDestroyOnLoad(_root);
        _canvas = _root.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = -10; // Behind the game's own windows and messages.
        var scaler = _root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f; // By height, so ultrawide screens do not blow it up.
        // No GraphicRaycaster is added, so the compass can never catch a click.
        var group = _root.AddComponent<CanvasGroup>();
        group.alpha = Plugin.Opacity.Value;
        group.interactable = false;
        group.blocksRaycasts = false;

        // Everything hangs from a frame at the chosen edge. The strip is nearest that edge, the number next to it.
        float edge = top ? 1f : 0f;
        float inward = top ? -1f : 1f;
        RectTransform frame = Box("Frame", _root.transform, width, StripHeight + BearingHeight);
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, edge);
        frame.anchoredPosition = new Vector2(0f, inward * Plugin.Distance.Value);
        frame.localScale = Vector3.one * Plugin.Scale.Value;

        RectTransform window = Box("Window", frame, width, StripHeight);
        window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, edge);
        window.anchoredPosition = Vector2.zero;
        window.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int((int)(width * 0.18f), 0);

        if (Plugin.Shade.Value > 0f)
        {
            _shadeTexture = FadedBar();
            RectTransform shade = Box("Shade", frame, width, StripHeight);
            shade.anchorMin = shade.anchorMax = shade.pivot = new Vector2(0.5f, edge);
            shade.anchoredPosition = Vector2.zero;
            shade.SetAsFirstSibling();
            var image = shade.gameObject.AddComponent<RawImage>();
            image.texture = _shadeTexture;
            image.color = new Color(0f, 0f, 0f, Plugin.Shade.Value);
            image.raycastTarget = false;
        }

        _tape = Box("Tape", window, 0f, StripHeight);
        // Half a window of extra marks on both sides of 0-360 lets the tape jump from 360 to 0 without a visible seam.
        int margin = (span / 2 / LabelStep + 2) * LabelStep;
        // All marks first and all text after them, so that each kind is drawn together.
        for (int degrees = -margin; degrees <= 360 + margin; degrees += TickStep)
        {
            bool labelled = degrees % LabelStep == 0;
            float height = Heading.IsPoint(degrees) ? 8f : labelled ? 6f : 4f;
            Bar(_tape, degrees * _perDegree, StripHeight / 2f - height / 2f, 1.5f, height, labelled ? Plain : Dim);
        }
        for (int degrees = -margin; degrees <= 360 + margin; degrees += LabelStep)
        {
            bool point = Heading.IsPoint(degrees);
            EdgedText(_tape, Heading.Label(degrees), degrees * _perDegree, -4.5f, 44f, point ? 15f : 11f,
                degrees % 360 == 0 ? Accent : point ? Plain : Dim, point);
        }

        // The mark for "straight ahead", drawn over the tape.
        float stripCentre = -inward * BearingHeight / 2f;
        Bar(frame, 0f, stripCentre + StripHeight / 2f - 5f, 2f, 10f, Accent);

        if (Plugin.ShowBearing.Value)
        {
            float y = inward * (StripHeight / 2f);
            _bearing = EdgedText(frame, "", 0f, y, 80f, 16f, Plain, true);
        }
    }

    public void SetVisible(bool visible)
    {
        if (_visible == visible || !Alive) return;
        _visible = visible;
        _canvas.enabled = visible;
    }

    public void SetHeading(float heading)
    {
        // Whole pixels keep the thin marks from shimmering while turning.
        float pixel = 1f / Mathf.Max(0.01f, _canvas.scaleFactor * Plugin.Scale.Value);
        float x = Mathf.Round(-heading * _perDegree / pixel) * pixel;
        if (x != _shownX)
        {
            _shownX = x;
            _tape.anchoredPosition = new Vector2(x, 0f);
        }

        int bearing = Heading.Bearing(heading);
        if (_bearing == null || bearing == _shownBearing) return;
        _shownBearing = bearing;
        string shown = bearing.ToString("000");
        foreach (TextMeshProUGUI text in _bearing) text.text = shown;
    }

    public void Destroy()
    {
        if (_shadeTexture != null) Object.Destroy(_shadeTexture);
        if (_root != null) Object.Destroy(_root);
    }

    private static RectTransform Box(string name, Transform parent, float width, float height)
    {
        var holder = new GameObject(name);
        var box = holder.AddComponent<RectTransform>();
        box.SetParent(parent, false);
        box.sizeDelta = new Vector2(width, height);
        return box;
    }

    private static void Bar(Transform parent, float x, float y, float width, float height, Color color)
    {
        PlainBar(parent, x, y, width + 1.5f, height + 1.5f, new Color(0f, 0f, 0f, Edge.a * color.a));
        PlainBar(parent, x, y, width, height, color);
    }

    private static void PlainBar(Transform parent, float x, float y, float width, float height, Color color)
    {
        RectTransform box = Box("Mark", parent, width, height);
        box.anchoredPosition = new Vector2(x, y);
        var image = box.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    // Dark copies behind the text keep it readable against a bright sky. The font's own outline would need a shader
    // variant that the game may not include.
    private static TextMeshProUGUI[] EdgedText(Transform parent, string value, float x, float y, float width,
        float size, Color color, bool bold)
    {
        var dark = new Color(0f, 0f, 0f, Edge.a * color.a);
        return new[]
        {
            Text(parent, value, x - 0.8f, y - 0.8f, width, size, dark, bold),
            Text(parent, value, x + 0.8f, y - 0.8f, width, size, dark, bold),
            Text(parent, value, x - 0.8f, y + 0.8f, width, size, dark, bold),
            Text(parent, value, x + 0.8f, y + 0.8f, width, size, dark, bold),
            Text(parent, value, x, y, width, size, color, bold)
        };
    }

    private static TextMeshProUGUI Text(Transform parent, string value, float x, float y, float width, float size,
        Color color, bool bold)
    {
        RectTransform box = Box("Text", parent, width, size + 4f);
        box.anchoredPosition = new Vector2(x, y);
        var text = box.gameObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = Font();
        if (font != null) text.font = font;
        text.fontSize = size;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    // Bender is the font of the game's own HUD.
    private static TMP_FontAsset Font()
    {
        if (_font != null) return _font;
        foreach (TMP_FontAsset font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (font == null || !font.name.Contains("bender", System.StringComparison.OrdinalIgnoreCase)) continue;
            if (_font == null || font.name.Length < _font.name.Length) _font = font; // The shortest name is the regular cut.
        }
        if (_font == null) _font = TMP_Settings.defaultFontAsset;
        return _font;
    }

    // Solid in the middle and clear at both ends, so the strip has no hard box around it.
    private static Texture2D FadedBar()
    {
        const int size = 64;
        var texture = new Texture2D(size, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int i = 0; i < size; i++)
        {
            float fromEdge = Mathf.Min(i, size - 1 - i) / (size * 0.5f);
            texture.SetPixel(i, 0, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, fromEdge * 1.6f)));
        }
        texture.Apply();
        return texture;
    }
}
