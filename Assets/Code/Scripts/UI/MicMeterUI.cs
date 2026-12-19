using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CurtainCall.Clap;

public class MicMeterUI : MonoBehaviour
{
    const float FlashDuration = 0.15f;

    [Header("UI")]
    public Image[] bars = new Image[10];
    public TMP_Text label;
    public GameObject spaceLabel;

    [Header("Colors")]
    public Color teal = new Color(0.31f, 0.82f, 0.77f);
    public Color gold = new Color(0.88f, 0.73f, 0.36f);
    public Color off = new Color(0.2f, 0.21f, 0.27f);

    [Header("Meter")]
    [Tooltip("이 값보다 작은 소리는 0칸으로 표시 (주변 잡음 무시)")]
    [Range(0f, 0.2f)]
    public float deadZone = 0.03f;

    [Tooltip("막대가 내려가는 속도")]
    public float fallSpeed = 1.5f;

    [Header("Test (에디터에서만 동작)")]
    public bool previewMode;

    [Range(0f, 1f)]
    public float previewLevel;

    public bool previewClap;

    private float shown;
    private float flashTime;
    private Vector3 originalScale;

    void Awake()
    {
        originalScale = transform.localScale;
    }

    void OnEnable()
    {
        ClapInput.OnClap += HandleClap;
    }

    void OnDisable()
    {
        ClapInput.OnClap -= HandleClap;
        transform.localScale = originalScale;
        shown = 0f;
        flashTime = 0f;
    }

    void Update()
    {
        // 빌드에서는 previewMode가 켜진 채 저장돼 있어도 무시한다
        bool preview = Application.isEditor && previewMode;

        var mic = MicClapDetector.Instance;
        bool micOn = preview ||
            (mic != null && ClapInput.MicEnabled && mic.IsRecording);

        float level = 0f;
        if (preview)
            level = previewLevel;
        else if (micOn)
            level = GetLevel(mic);

        if (level < deadZone)
            level = 0f;

        if (preview && previewClap)
        {
            previewClap = false;
            flashTime = FlashDuration;
        }

        if (!micOn)
        {
            shown = 0f;
            flashTime = 0f;
        }

        // 올라갈 때는 즉시, 내려갈 때는 천천히
        shown = Mathf.Max(level, shown - Time.unscaledDeltaTime * fallSpeed);

        bool flashing = flashTime > 0f;
        UpdateLabels(micOn);
        UpdateBars(flashing);

        float scale = flashing ? 1f + 0.1f * (flashTime / FlashDuration) : 1f;
        transform.localScale = originalScale * scale;

        flashTime = Mathf.Max(0f, flashTime - Time.unscaledDeltaTime);
    }

    // 0.5 = 박수 인정 기준. 기준을 넘으면 금색 칸이 켜진다
    static float GetLevel(MicClapDetector mic)
    {
        float threshold = mic.Threshold;
        float current = mic.CurrentLevel;

        if (current < threshold)
            return Mathf.InverseLerp(0f, threshold, current) * 0.5f;

        float loud = Mathf.Max(threshold + 0.001f, mic.LoudClapPeak);
        return 0.5f + Mathf.InverseLerp(threshold, loud, current) * 0.5f;
    }

    void UpdateLabels(bool micOn)
    {
        if (label != null)
        {
            label.text = micOn ? "MIC\nON" : "MIC\nOFF";
            label.color = micOn ? Color.white : Color.gray;
        }

        if (spaceLabel != null && spaceLabel.activeSelf == micOn)
            spaceLabel.SetActive(!micOn);
    }

    void UpdateBars(bool flashing)
    {
        int lit = Mathf.CeilToInt(shown * bars.Length);
        int tealCount = bars.Length / 2;

        for (int i = 0; i < bars.Length; i++)
        {
            if (bars[i] == null) continue;

            if (flashing)
                bars[i].color = gold;
            else if (i >= lit)
                bars[i].color = off;
            else
                bars[i].color = i < tealCount ? teal : gold;
        }
    }

    void HandleClap(float strength)
    {
        if (ClapInput.MicEnabled)
            flashTime = FlashDuration;
    }

#if UNITY_EDITOR
    // 컴포넌트 우클릭 > "막대 UI 자동 생성" (1920x1080 기준 크기)
    [ContextMenu("막대 UI 자동 생성")]
    void BuildUI()
    {
        var root = transform as RectTransform;
        if (root == null)
        {
            Debug.LogError("Canvas 안의 UI 오브젝트에 붙여 주세요.", this);
            return;
        }

        foreach (var bar in bars)
        {
            if (bar != null)
            {
                Debug.LogWarning("이미 연결된 막대가 있어서 만들지 않았어요.", this);
                return;
            }
        }

        UnityEditor.Undo.RecordObject(this, "Build Mic UI");
        UnityEditor.Undo.RecordObject(root, "Build Mic UI");

        // 화면 오른쪽 아래
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(1f, 0f);
        root.anchoredPosition = new Vector2(-40f, 24f);
        root.sizeDelta = new Vector2(430f, 100f);

        const int count = 10;
        const float width = 17f, gap = 10f;
        float total = count * width + (count - 1) * gap;

        bars = new Image[count];
        for (int i = 0; i < count; i++)
        {
            var rt = CreateChild("Bar " + (i + 1), root);
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = Vector2.zero;
            rt.sizeDelta = new Vector2(width, Mathf.Lerp(14f, 56f, i / (count - 1f)));
            rt.anchoredPosition = new Vector2(-total + i * (width + gap), 0f);

            bars[i] = rt.gameObject.AddComponent<Image>();
            bars[i].color = off;
            bars[i].raycastTarget = false;
        }

        if (label == null)
        {
            var rt = CreateChild("Label", root);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.sizeDelta = new Vector2(120f, 100f);
            rt.anchoredPosition = Vector2.zero;

            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = "MIC\nON";
            text.fontSize = 40f;
            text.alignment = TextAlignmentOptions.BottomLeft;
            text.raycastTarget = false;
            label = text;
        }

        UnityEditor.EditorUtility.SetDirty(this);
    }

    static RectTransform CreateChild(string childName, RectTransform parent)
    {
        var go = new GameObject(childName, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Build Mic UI");
        return (RectTransform)go.transform;
    }
#endif
}