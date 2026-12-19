#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif

// 메뉴 [CurtainCall > 설정 창 만들기]: 현재 씬에 설정 창 UI를 만들고 전부 연결한다.
public static class SettingsWindowBuilder
{
    static readonly Color Navy = new Color(0.06f, 0.07f, 0.11f);
    static readonly Color ButtonColor = new Color(0.15f, 0.17f, 0.25f);
    static readonly Color Teal = new Color(0.31f, 0.82f, 0.77f);
    static readonly Color Gold = new Color(0.88f, 0.73f, 0.36f);
    static readonly Color Off = new Color(0.2f, 0.21f, 0.27f);

    static TMP_FontAsset font;
    static Sprite rounded;

    [MenuItem("CurtainCall/설정 창 만들기")]
    static void Build()
    {
        font = FindKoreanFont();
        if (font == null)
        {
            EditorUtility.DisplayDialog("한글 폰트가 필요해요",
                "한글이 들어 있는 TMP 폰트를 찾지 못했어요.\n\n" +
                "1. 한글 폰트(.ttf/.otf)를 Assets에 넣기\n" +
                "2. 폰트 우클릭 > Create > TextMeshPro > Font Asset\n" +
                "3. 이 메뉴를 다시 실행", "확인");
            return;
        }
        rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        // Canvas
        var root = new GameObject("SettingsCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(root, "Build Settings Window");
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100; // HUD보다 위
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var ui = root.AddComponent<SettingsWindow>();

        // 어둡게 덮는 배경 + 패널
        var window = Box("Window", root.transform, new Color(0f, 0f, 0f, 0.75f), false);
        Stretch(window);
        ui.window = window.gameObject;

        var panel = Box("Panel", window, Navy, true);
        panel.sizeDelta = new Vector2(1060f, 800f);

        Label("Title", panel, "설정", 52f, 60f, 40f, 940f, 70f, TextAlignmentOptions.Center);

        // 마이크 감도
        Label("SensitivityLabel", panel, "마이크 감도",
            32f, 60f, 150f, 260f, 50f);

        ui.sensitivitySlider = MakeSlider(
            "SensitivitySlider", panel, 320f, 160f, 680f, 0f, 100f);

        ui.sensitivitySlider.wholeNumbers = true;

        ui.sensitivityValue = Label(
            "SensitivityValue", panel, "50",
            32f, 930f, 150f, 70f, 50f, TextAlignmentOptions.Center);

            ui.sensitivityValue.gameObject.SetActive(false);

        // 마이크 입력 레벨
        Label("MicLevelLabel", panel, "마이크 입력 레벨",
            32f, 60f, 220f, 260f, 50f);

        ui.bars = new Image[10];

        for (int i = 0; i < ui.bars.Length; i++)
        {
            float height = 28f;

            var bar = Box("Bar " + (i + 1), panel, Off, false);

            Place(bar, 320f + i * 69f,
                231f, 59f, height);

            ui.bars[i] = bar.GetComponent<Image>();
            ui.bars[i].raycastTarget = false;
        }

        ui.micStatus = Label("MicStatus", panel, "",
            22f, 320f, 270f, 680f, 35f);

        ui.micStatus.color = new Color(0.66f, 0.66f, 0.63f);

        // 박수 보정
        Label("CalibrateLabel", panel, "박수 보정",
            32f, 60f, 315f, 260f, 60f);

        ui.calibrateButton = MakeButton(
            "CalibrateButton", panel, "다시 하기",
            320f, 315f, 680f, 60f, out _);

        // 입력 방식
        Label("InputModeLabel", panel, "입력 방식",
            32f, 60f, 390f, 260f, 60f);

        ui.inputModeButton = MakeButton(
            "InputModeButton", panel, "마이크",
            320f, 390f, 680f, 60f, out ui.inputModeText);

        // 배경음악
        Label("BgmLabel", panel, "배경 음악",
            32f, 60f, 480f, 260f, 50f);

        ui.bgmSlider = MakeSlider(
            "BgmSlider", panel, 320f, 490f, 680f, 0f, 1f);

        // 효과음
        Label("SfxLabel", panel, "효과음",
            32f, 60f, 555f, 260f, 50f);

        ui.sfxSlider = MakeSlider(
            "SfxSlider", panel, 320f, 565f, 680f, 0f, 1f);

        // 아래 버튼
        ui.continueButton = MakeButton("ContinueButton", panel, "계속하기", 60f, 670f, 455f, 80f, out _);
        ui.titleButton = MakeButton("TitleButton", panel, "타이틀 화면으로", 545f, 670f, 455f, 80f, out _);

        // 보정 화면
        var calibration = Box("CalibrationPanel", panel, Navy, true);
        Stretch(calibration);
        ui.calibrationPanel = calibration.gameObject;
        ui.calibrationText = Label("Text", calibration, "", 46f, 60f, 180f, 940f, 320f, TextAlignmentOptions.Center);
        ui.calibrationCloseButton = MakeButton("CloseButton", calibration, "취소", 350f, 590f, 360f, 80f, out ui.calibrationCloseText);

        // 타이틀 이동 확인
        var confirm = Box("ConfirmPanel", panel, Navy, true);
        Stretch(confirm);
        ui.confirmPanel = confirm.gameObject;
        Label("Text", confirm, "타이틀 화면으로 갈까요?\n<size=75%>진행 중인 스테이지는 처음부터 다시 시작돼요</size>",
            46f, 60f, 180f, 940f, 320f, TextAlignmentOptions.Center);
        
        ui.confirmYesButton = MakeButton("YesButton", confirm,
            "타이틀로", 60f, 590f, 455f, 80f, out _);

        ui.confirmNoButton = MakeButton("NoButton", confirm,
            "취소", 545f, 590f, 455f, 80f, out _);


        calibration.gameObject.SetActive(false);
        confirm.gameObject.SetActive(false);

        EnsureEventSystem();
        Selection.activeGameObject = root;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
    }

    static TMP_FontAsset FindKoreanFont()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
        {
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset != null && asset.HasCharacter('설', true, true) && asset.HasCharacter('쳐', true, true))
                return asset;
        }
        return null;
    }

    static void EnsureEventSystem()
    {
#if UNITY_2023_1_OR_NEWER
        var existing = Object.FindAnyObjectByType<EventSystem>();
#else
        var existing = Object.FindObjectOfType<EventSystem>();
#endif
        if (existing != null) return;

        var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        go.AddComponent<InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
        Undo.RegisterCreatedObjectUndo(go, "Build Settings Window");
    }

    // ---------- UI 조각 ----------
    static RectTransform Box(string name, Transform parent, Color color, bool round)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        if (round) Round(image);
        return (RectTransform)go.transform;
    }

    static void Round(Image image)
    {
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 0.5f;
    }

    static TMP_Text Label(string name, Transform parent, string value, float size,
        float x, float y, float w, float h, TextAlignmentOptions align = TextAlignmentOptions.Left)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.alignment = align;
        text.color = Color.white;
        text.raycastTarget = false;
        Place((RectTransform)go.transform, x, y, w, h);
        return text;
    }

    static Button MakeButton(string name, Transform parent, string value,
        float x, float y, float w, float h, out TMP_Text text)
    {
        var rt = Box(name, parent, Color.white, true);
        Place(rt, x, y, w, h);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = rt.GetComponent<Image>();

        var colors = button.colors;
        colors.normalColor = ButtonColor;
        colors.highlightedColor = colors.selectedColor = new Color(0.5f, 0.4f, 0.18f);
        colors.pressedColor = new Color(0.36f, 0.29f, 0.13f);
        colors.disabledColor = new Color(0.11f, 0.12f, 0.16f);
        button.colors = colors;

        text = Label("Text", rt, value, 32f, 0f, 0f, w, h, TextAlignmentOptions.Center);
        return button;
    }

    static Slider MakeSlider(string name, Transform parent, float x, float y, float w, float min, float max)
    {
        var go = DefaultControls.CreateSlider(new DefaultControls.Resources());
        go.name = name;
        go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, x, y, w, 30f);

        var slider = go.GetComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        go.transform.Find("Background").GetComponent<Image>().color = Off;
        slider.fillRect.GetComponent<Image>().color =
            new Color(0.40f, 0.45f, 0.58f);

        var colors = slider.colors;
        colors.highlightedColor = colors.selectedColor = colors.pressedColor = Gold;
        slider.colors = colors;
        return slider;
    }

    // 부모의 왼쪽 위를 기준으로 배치
    static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
#endif
