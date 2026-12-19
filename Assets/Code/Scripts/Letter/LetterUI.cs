using System.Collections;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

/// 편지 창 (최소 버전). 연출은 나중에 Show/CloseRoutine에 추가하면 된다.
/// 주의: 꺼지는 panel이 아니라 항상 켜져 있는 Canvas에 붙인다.
[DefaultExecutionOrder(-50)]
public class LetterUI : MonoBehaviour
{
    public static LetterUI I { get; private set; }

    [SerializeField] GameObject panel;
    [SerializeField] TMP_Text titleText;
    [SerializeField] TMP_Text bodyText;
    [Tooltip("열리자마자 닫히지 않도록 입력을 무시하는 시간(초)")]
    [SerializeField] float inputDelay = 0.3f;

    /// 편지를 읽는 중이면 true. 박수/이동 입력에서 확인한다.
    public bool IsOpen { get; private set; }

    float openedAt;
    float previousTimeScale = 1f;
    bool closing;

    void Awake()
    {
        I = this;
        panel.SetActive(false);
    }

    void OnDestroy()
    {
        if (I == this) I = null;
    }

    public void Show(string title, string body)
    {
        if (IsOpen) return;

        titleText.text = title;
        bodyText.text = body;
        panel.SetActive(true);

        IsOpen = true;
        openedAt = Time.unscaledTime;
        previousTimeScale = Time.timeScale; // 일시정지 창에서 열었다면 0으로 복귀해야 한다
        Time.timeScale = 0f;
    }

    void Update()
    {
        if (!IsOpen || closing) return;
        if (Time.unscaledTime - openedAt < inputDelay) return;
        if (ClosePressed()) StartCoroutine(CloseRoutine());
    }

    IEnumerator CloseRoutine()
    {
        closing = true;
        yield return null; // 닫기용 Space가 같은 프레임에 박수로 처리되지 않게 한 프레임 대기

        panel.SetActive(false);
        Time.timeScale = previousTimeScale;
        IsOpen = false;
        closing = false;
    }

    static bool ClosePressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        Keyboard k = Keyboard.current;
        Mouse m = Mouse.current;
        return (k != null && (k.spaceKey.wasPressedThisFrame
                           || k.enterKey.wasPressedThisFrame
                           || k.numpadEnterKey.wasPressedThisFrame))
            || (m != null && m.leftButton.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Space)
            || Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetMouseButtonDown(0);
#endif
    }
}
