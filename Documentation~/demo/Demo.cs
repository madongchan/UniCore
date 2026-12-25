using System;
using System.Collections;
using System.Collections.Generic;
using UniCore.Sprites;
using UniCore.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// README의 움직이는 그림에 나오는 화면입니다. 버튼, 팝업, 캐릭터는 UniCore 컴포넌트를 그대로 부릅니다.
/// 빈 씬의 오브젝트에 붙이고 Play하면 같은 8초가 되풀이됩니다.
/// </summary>
public sealed class Demo : MonoBehaviour
{
    public const float LoopSeconds = 8f;
    public const int Width = 800;
    public const int Height = 360;

    private static readonly Color Paper = Hex("#EEF0EC");
    private static readonly Color Card = Hex("#FFFFFF");
    private static readonly Color Soft = Hex("#F3F4F1");
    private static readonly Color Line = Hex("#DCDFD8");
    private static readonly Color Ink = Hex("#24303A");
    private static readonly Color Muted = Hex("#56626D");
    private static readonly Color Teal = Hex("#2F6F6A");
    private static readonly Color Amber = Hex("#E3A14F");

    public Camera View { get; private set; }

    private readonly Dictionary<int, Sprite> _rounded = new Dictionary<int, Sprite>();
    private Font _font;
    private RectTransform _root;

    private PressButton _button;
    private RectTransform _finger;
    private Image _fingerImage;
    private Text _gems;
    private Text _pressNote;
    private int _clicks;

    private PopupStack _stack;
    private Popup _settings;
    private Popup _confirm;
    private Text _stackNote;
    private Image _backKey;
    private Text _backText;

    private SpriteClipPlayer _player;
    private Text _clipNote;
    private readonly List<RectTransform> _dashes = new List<RectTransform>();

    private float _time;
    private float _previous = -1f;

    private void Awake()
    {
        _font = Font.CreateDynamicFontFromOSFont(new[] { "Noto Sans KR", "Malgun Gothic" }, 32);
        BuildCamera();
        BuildButtonPanel(Panel(14, "PressButton", "누르는 느낌, 연속 누름 막기"));
        BuildPopupPanel(Panel(276, "PopupStack", "연 순서의 반대로 닫기"));
        BuildSpritePanel(Panel(538, "SpriteClipPlayer", "이름으로 동작 재생"));
    }

    private void Update()
    {
        float now = _time % LoopSeconds;
        if (now < _previous)
        {
            _previous = -1f;
        }

        RunButton(now);
        RunPopups(now);
        RunSprite(now);
        _previous = now;
        _time += Time.deltaTime;
    }

    private bool Reached(float at, float now) => _previous < at && now >= at;

    // ---- PressButton ----

    private void BuildButtonPanel(RectTransform panel)
    {
        Label(panel, "보석", 124, 92, 200, 20, 13, Muted);
        _gems = Label(panel, "0", 124, 126, 200, 48, 38, Ink, true);

        Image face = Box(panel, 34, 174, 180, 52, 14, Teal);
        face.raycastTarget = true;
        _button = face.gameObject.AddComponent<PressButton>();
        _button.targetGraphic = face;
        ColorBlock colors = _button.colors;
        colors.pressedColor = new Color(0.82f, 0.86f, 0.86f);
        colors.selectedColor = Color.white;
        _button.colors = colors;
        _button.PressedScale = 0.92f;
        _button.ScaleSeconds = 0.12f;
        _button.RepeatBlockSeconds = 0.8f;
        _button.onClick.AddListener(() => _clicks++);
        Label(face.rectTransform, "보석 100개 받기", 90, 26, 180, 30, 16, Card, true);

        _pressNote = Chip(panel, 290, "빠르게 두 번 누릅니다");

        _fingerImage = Box(panel, 0, 0, 30, 30, 15, new Color(Ink.r, Ink.g, Ink.b, 0.28f));
        _finger = _fingerImage.rectTransform;
        _finger.pivot = new Vector2(0.5f, 0.5f);
    }

    private void RunButton(float now)
    {
        Vector2 rest = new Vector2(196, -262);
        Vector2 target = new Vector2(160, -204);
        float go = Ease(Mathf.InverseLerp(0.4f, 1.0f, now)) - Ease(Mathf.InverseLerp(2.1f, 2.8f, now));
        _finger.anchoredPosition = Vector2.LerpUnclamped(rest, target, go);
        _fingerImage.color = new Color(Ink.r, Ink.g, Ink.b, 0.3f * Mathf.Clamp01(go * 3f));

        var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        GameObject button = _button.gameObject;
        if (Reached(1.12f, now) || Reached(1.52f, now))
        {
            ExecuteEvents.Execute(button, pointer, ExecuteEvents.pointerDownHandler);
        }

        if (Reached(1.32f, now) || Reached(1.72f, now))
        {
            int before = _clicks;
            ExecuteEvents.Execute(button, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button, pointer, ExecuteEvents.pointerClickHandler);
            _pressNote.text = _clicks > before ? "onClick 1번 실행" : "두 번째 누름은 무시";
        }

        bool down = (now >= 1.12f && now < 1.32f) || (now >= 1.52f && now < 1.72f);
        _finger.localScale = Vector3.one * (down ? 0.78f : 1f);

        if (Reached(7.4f, now))
        {
            _clicks = 0;
            _pressNote.text = "빠르게 두 번 누릅니다";
        }

        _gems.text = (_clicks * 100).ToString();
    }

    // ---- PopupStack ----

    private void BuildPopupPanel(RectTransform panel)
    {
        RectTransform screen = Box(panel, 14, 76, 220, 196, 12, Soft).rectTransform;
        screen.gameObject.AddComponent<Mask>();
        Box(screen, 14, 14, 90, 12, 6, Line);
        Box(screen, 180, 10, 26, 20, 8, Line);
        for (int i = 0; i < 3; i++)
        {
            Box(screen, 14, 44 + i * 48, 192, 38, 9, Card);
            Box(screen, 24, 53 + i * 48, 20, 20, 6, Line);
            Box(screen, 52, 58 + i * 48, 90 - i * 14, 9, 4, Line);
        }

        _stack = screen.gameObject.AddComponent<PopupStack>();

        _settings = NewPopup(screen, 184, 132, "설정", out RectTransform settings);
        for (int i = 0; i < 2; i++)
        {
            Label(settings, i == 0 ? "배경음" : "효과음", 46, 58 + i * 34, 60, 22, 13, Ink);
            Box(settings, 126, 48 + i * 34, 40, 20, 10, Teal);
            Box(settings, 148, 50 + i * 34, 16, 16, 8, Card);
        }

        _confirm = NewPopup(screen, 158, 98, "처음부터 할까요?", out RectTransform confirm);
        Label(Box(confirm, 14, 50, 62, 32, 9, Soft).rectTransform, "취소", 31, 16, 60, 22, 13, Ink);
        Label(Box(confirm, 82, 50, 62, 32, 9, Amber).rectTransform, "확인", 31, 16, 60, 22, 13, Ink, true);

        _backKey = Box(panel, 14, 278, 70, 30, 9, Soft);
        _backText = Label(_backKey.rectTransform, "Back()", 35, 15, 70, 22, 13, Ink);
        _stackNote = Chip(panel, 293, "Count 0");
        RectTransform chip = (RectTransform)_stackNote.transform.parent;
        chip.anchoredPosition = new Vector2(92, -278);
        chip.sizeDelta = new Vector2(142, 30);
        _stackNote.rectTransform.anchoredPosition = new Vector2(71, -15);
    }

    private Popup NewPopup(RectTransform screen, float width, float height, string title, out RectTransform card)
    {
        Image dim = Box(screen, 0, 0, 220, 196, 12, new Color(Ink.r, Ink.g, Ink.b, 0.32f));
        dim.name = title;
        dim.gameObject.AddComponent<CanvasGroup>();
        Popup popup = dim.gameObject.AddComponent<Popup>();
        card = Box(dim.rectTransform, 110, 98, width, height, 14, Card).rectTransform;
        card.pivot = new Vector2(0.5f, 0.5f);
        Label(card, title, width / 2, 24, width, 24, 15, Ink, true);
        dim.gameObject.SetActive(false);
        return popup;
    }

    private void RunPopups(float now)
    {
        if (Reached(2.2f, now))
        {
            _stack.Open(_settings);
        }

        if (Reached(3.4f, now))
        {
            _stack.Open(_confirm);
        }

        // 위의 팝업이 흐려진 다음에 HandleBack으로 닫습니다.
        if (Reached(4.9f, now) || Reached(6.3f, now))
        {
            _stack.HandleBack();
        }

        Animate(_confirm, now, 3.4f, 4.9f);
        Animate(_settings, now, 2.2f, 6.3f);

        float press = Mathf.Max(Pulse(now, 4.65f, 5.1f), Pulse(now, 6.05f, 6.5f));
        _backKey.color = Color.Lerp(Soft, Teal, press);
        _backText.color = Color.Lerp(Ink, Card, press);
        _backKey.rectTransform.localScale = Vector3.one;
        _stackNote.text = "Count " + _stack.Count;
    }

    private static void Animate(Popup popup, float now, float openAt, float closeAt)
    {
        if (!popup.IsOpen)
        {
            return;
        }

        float shown = Ease(Mathf.InverseLerp(openAt, openAt + 0.28f, now));
        float leaving = Mathf.InverseLerp(closeAt - 0.2f, closeAt, now);
        popup.GetComponent<CanvasGroup>().alpha = shown * (1f - leaving * 0.9f);
        popup.transform.GetChild(0).localScale = Vector3.one * (0.86f + 0.14f * shown - 0.08f * leaving);
    }

    // ---- SpriteClipPlayer ----

    private void BuildSpritePanel(RectTransform panel)
    {
        RectTransform stage = Box(panel, 14, 76, 220, 196, 12, Soft).rectTransform;
        stage.gameObject.AddComponent<Mask>();
        Box(stage, 0, 150, 220, 3, 1, Line);
        for (int i = 0; i < 6; i++)
        {
            _dashes.Add(Box(stage, i * 44, 164, 18, 4, 2, Line).rectTransform);
        }

        var cat = new GameObject("Cat", typeof(SpriteRenderer));
        // 캔버스 가운데가 월드 원점이고 캔버스 1칸이 월드 1입니다.
        cat.transform.position = new Vector3(538 + 124 - Width / 2f, Height / 2f - (14 + 76 + 150), 0f);
        cat.GetComponent<SpriteRenderer>().sortingOrder = 10;
        _player = cat.AddComponent<SpriteClipPlayer>();
        _player.ClipSet = CatArt.Clips();
        _player.Finished += name =>
        {
            _clipNote.text = "Finished(\"" + name + "\")";
            _player.Play("walk");
        };
        _player.Play("walk");

        _clipNote = Chip(panel, 290, "Play(\"walk\")");
    }

    private void RunSprite(float now)
    {
        if (Reached(2.5f, now) || Reached(5.5f, now))
        {
            _player.Play("jump");
            _clipNote.text = "Play(\"jump\")";
        }

        if (Reached(4.0f, now) || Reached(7.0f, now))
        {
            _clipNote.text = "Play(\"walk\")";
        }

        for (int i = 0; i < _dashes.Count; i++)
        {
            // 8초에 다섯 바퀴를 돌아 처음 자리로 돌아옵니다.
            float x = Mathf.Repeat(i * 44 - now * 165f, 264f) - 22f;
            _dashes[i].anchoredPosition = new Vector2(x, -164);
        }
    }

    // ---- 그리기 ----

    private void BuildCamera()
    {
        View = new GameObject("View", typeof(Camera)).GetComponent<Camera>();
        View.orthographic = true;
        View.orthographicSize = Height / 2f;
        View.transform.position = new Vector3(0, 0, -10);
        View.clearFlags = CameraClearFlags.SolidColor;
        View.backgroundColor = Paper;
        View.targetTexture = new RenderTexture(Width * 2, Height * 2, 24);

        new GameObject("Events", typeof(EventSystem));
        var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = View;
        canvas.planeDistance = 10;
        canvasObject.GetComponent<CanvasScaler>().scaleFactor = 2;
        _root = (RectTransform)canvasObject.transform;
    }

    private RectTransform Panel(float x, string className, string what)
    {
        RectTransform panel = Box(_root, x, 14, 248, 332, 18, Card).rectTransform;
        Label(panel, className, 124, 28, 240, 30, 19, Ink, true);
        Label(panel, what, 124, 53, 240, 22, 13, Muted);
        return panel;
    }

    private Text Chip(RectTransform parent, float y, string value)
    {
        RectTransform chip = Box(parent, 14, y, 220, 30, 9, Soft).rectTransform;
        return Label(chip, value, 110, 15, 220, 24, 13, Teal, true);
    }

    private Image Box(RectTransform parent, float x, float y, float width, float height, int radius, Color color)
    {
        var image = new GameObject("Box", typeof(Image)).GetComponent<Image>();
        RectTransform rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        image.sprite = Rounded(radius);
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Text Label(RectTransform parent, string value, float x, float y, float width, float height, int size, Color color, bool bold = false)
    {
        var text = new GameObject("Text", typeof(Text)).GetComponent<Text>();
        RectTransform rect = text.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        text.font = _font;
        text.fontSize = size;
        // 운영체제 글꼴이 가장 가는 굵기로 읽히므로 모두 굵게 하고, 강조는 한 번 더 겹쳐 그립니다.
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.color = color;
        text.text = value;
        text.raycastTarget = false;
        if (bold)
        {
            Shadow weight = text.gameObject.AddComponent<Shadow>();
            weight.effectColor = color;
            weight.effectDistance = new Vector2(0.45f, 0f);
        }

        return text;
    }

    // 둥근 사각형을 두 배 해상도로 만들어 9칸으로 늘려 씁니다.
    private Sprite Rounded(int radius)
    {
        if (_rounded.TryGetValue(radius, out Sprite sprite))
        {
            return sprite;
        }

        int r = radius * 2;
        int size = r * 2 + 2;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(r - (x + 0.5f), (x + 0.5f) - (size - r), 0);
                float dy = Mathf.Max(r - (y + 0.5f), (y + 0.5f) - (size - r), 0);
                float alpha = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
            }
        }

        texture.Apply();
        sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 200, 0,
            SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        _rounded[radius] = sprite;
        return sprite;
    }

    private static float Ease(float t) => t * t * (3f - 2f * t);

    private static float Pulse(float now, float from, float to)
    {
        return Mathf.Min(Mathf.InverseLerp(from, from + 0.1f, now), 1f - Mathf.InverseLerp(to - 0.1f, to, now));
    }

    private static Color Hex(string value)
    {
        ColorUtility.TryParseHtmlString(value, out Color color);
        return color;
    }
}
