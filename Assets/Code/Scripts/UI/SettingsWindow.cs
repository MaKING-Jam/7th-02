using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using CurtainCall.Clap;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

// 설정 창. 스테이지에서는 Esc로, 타이틀에서는 버튼의 OnClick에 Open()을 연결해서 연다.
// UI는 메뉴 [CurtainCall > 설정 창 만들기]로 자동 생성한다.
public class SettingsWindow : MonoBehaviour
{
    // 열려 있는 동안 true. 이 동안 박수 신호는 ClapInput.Blocked로 막음.
    public static bool IsOpen { get; private set; }

    // 게임오버 연출 중처럼 Esc로 열리면 안 될 때 true로 바꾼다. 씬이 바뀌면 false로 돌아온다.
    public static bool Blocked;

    [Header("창")]
    public GameObject window;
    public Slider sensitivitySlider;
    public TMP_Text sensitivityValue;
    public Image[] bars = new Image[10];
    public TMP_Text micStatus;
    public Button calibrateButton;
    public Button inputModeButton;
    public TMP_Text inputModeText;
    public Slider bgmSlider;
    public Slider sfxSlider;
    public Button continueButton;
    public Button titleButton;

    [Header("타이틀 이동 확인")]
    public GameObject confirmPanel;
    public Button confirmYesButton;
    public Button confirmNoButton;

    [Header("설정")]
    public string titleSceneName = "Title";

    [Header("색")]
    public Color teal = new Color(0.85f, 0.85f, 0.85f);
    public Color gold = new Color(0.88f, 0.73f, 0.36f);
    public Color off = new Color(0.2f, 0.21f, 0.27f);

    private float shown;
    private bool inputModeShown; // 버튼에 표시 중인 입력 방식. true면 마이크
    private bool blockingClaps; // 박수 신호를 이 창이 막아 둔 상태인지

    bool InTitle => SceneManager.GetActiveScene().name == titleSceneName;

    void Awake()
    {
        IsOpen = false;
        Blocked = false;
        window.SetActive(false);

        sensitivitySlider.onValueChanged.AddListener(v =>
        {
            // 감도 0~100, 높을수록 작은 박수도 인식. 박수 감지기에 바로 반영됨
            ClapCalibrationStore.Sensitivity = SensitivitySlider.SliderToScale(v / 100f);
            sensitivityValue.text = Mathf.RoundToInt(v).ToString();
        });
        bgmSlider.onValueChanged.AddListener(v => GameSettings.BgmVolume = v);
        sfxSlider.onValueChanged.AddListener(v => GameSettings.SfxVolume = v);

        inputModeButton.onClick.AddListener(ToggleInputMode);
        calibrateButton.onClick.AddListener(() => OpenCalibration(calibrateButton));
        continueButton.onClick.AddListener(Close);
        titleButton.onClick.AddListener(() =>
        {
            confirmPanel.SetActive(true);
            Select(confirmNoButton);
        });
        confirmNoButton.onClick.AddListener(CloseConfirm);
        confirmYesButton.onClick.AddListener(GoToTitle);

        // 방향키로 뒤에 가려진 버튼까지 이동하지 않게 범위를 제한
        LinkPair(confirmYesButton, confirmNoButton);
    }

    static void LinkPair(Button left, Button right)
    {
        left.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = right };
        right.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = left };
    }

    void OnDestroy()
    {
        // 창이 열린 채 씬이 바뀌어도 게임이 멈추거나 박수가 막힌 상태로 남지 않게
        if (blockingClaps) ClapInput.Blocked = false;
        if (!IsOpen) return;
        IsOpen = false;
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (EscapePressed())
            HandleEscape();

        if (IsOpen)
            UpdateMeter();
    }

    static bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    void HandleEscape()
    {
        if (ClapCalibration.IsOpen) return; // 캘리브레이션 화면이 떠 있는 동안은 무시
        if (!IsOpen)
        {
            if (!InTitle && !Blocked) Open();
        }
        else if (confirmPanel.activeSelf) CloseConfirm();
        else Close();
    }

    // ---------- 열기 / 닫기 ----------
    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        Time.timeScale = 0f;
        blockingClaps = true;
        ClapInput.Blocked = true;

        window.SetActive(true);
        confirmPanel.SetActive(false);
        titleButton.gameObject.SetActive(!InTitle);

        float sensitivity = Mathf.Round(SensitivitySlider.ScaleToSlider(ClapCalibrationStore.Sensitivity) * 100f);
        sensitivitySlider.SetValueWithoutNotify(sensitivity);
        sensitivityValue.text = sensitivity.ToString();
        bgmSlider.SetValueWithoutNotify(GameSettings.BgmVolume);
        sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        RefreshInputMode();

        shown = 0f;
        Select(continueButton);
    }

    public void Close()
    {
        if (!IsOpen) return;
        GameSettings.Save();
        Select(null);
        window.SetActive(false);
        IsOpen = false;
        Time.timeScale = 1f;
        StartCoroutine(AllowClaps());
    }

    // Space로 버튼을 눌러 닫은 경우, 손을 떼는 순간 박수가 나지 않도록 뗄 때까지 기다림
    IEnumerator AllowClaps()
    {
        while (Input.GetKey(KeyCode.Space)) yield return null;
        if (IsOpen) yield break;
        blockingClaps = false;
        ClapInput.Blocked = false;
    }

    void CloseConfirm()
    {
        confirmPanel.SetActive(false);
        Select(titleButton);
    }

    void GoToTitle()
    {
        if (!Application.CanStreamedLevelBeLoaded(titleSceneName))
        {
            Debug.LogError($"'{titleSceneName}' 씬이 Build Settings(Build Profiles)의 씬 목록에 없어요.", this);
            return;
        }
        Close();
        SceneManager.LoadScene(titleSceneName);
    }

    // ---------- 입력 방식, 박수 보정 ----------
    void ToggleInputMode()
    {
        // 보정한 적이 없거나 마이크가 바뀌었으면 보정부터. 끝나면 보정 화면이 입력 방식도 정함
        if (!ClapInput.MicEnabled && ClapCalibration.GetStatus() != CalibrationStatus.Optional)
        {
            OpenCalibration(inputModeButton);
            return;
        }
        ClapInput.MicEnabled = !ClapInput.MicEnabled;
        RefreshInputMode();
    }

    void RefreshInputMode()
    {
        inputModeShown = ClapInput.MicEnabled;
        inputModeText.text = inputModeShown ? "마이크" : "Space";
    }

    // 캘리브레이션 씬을 열고, 끝나면 이 창으로 돌아와 returnTo 버튼 선택
    void OpenCalibration(Button returnTo)
    {
        if (!Application.CanStreamedLevelBeLoaded(ClapCalibration.SceneName))
        {
            Debug.LogError($"'{ClapCalibration.SceneName}' 씬이 Build Settings의 씬 목록에 없음", this);
            return;
        }
        Select(null);
        window.SetActive(false); // 캘리브레이션 화면을 가리지 않게
        ClapCalibration.Open(_ => StartCoroutine(ReturnFromCalibration(returnTo)));
    }

    IEnumerator ReturnFromCalibration(Button returnTo)
    {
        window.SetActive(true);
        RefreshInputMode();
        yield return null; // 보정 화면에서 누른 Enter가 이 창의 버튼까지 누르지 않게
        Select(returnTo);
    }

    static void Select(Selectable target)
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(target != null ? target.gameObject : null);
    }

    // ---------- 마이크 레벨 ----------
    void UpdateMeter()
    {
        var detector = MicClapDetector.Instance;
        bool micOn = ClapInput.MicEnabled && detector != null && detector.IsRecording;
        if (inputModeShown != ClapInput.MicEnabled) RefreshInputMode(); // 마이크가 끊겨 Space로 바뀐 경우

        micStatus.text =
            micOn ? "금색까지 올라오면 박수로 인식돼요"
            : ClapInput.MicEnabled ? "게임을 시작하면 마이크가 켜져요"
            : ClapInput.MicFailReason != null ? $"{ClapInput.MicFailReason} Space 키로 박수를 쳐요"
            : "Space 키로 박수를 쳐요";

        // 금색 막대가 시작되는 높이가 실제 박수 기준값
        float level = micOn ? MicMeterUI.LevelToHeight(detector.CurrentLevel, detector.ActiveThreshold, 0.5f) : 0f;

        // timeScale이 0이므로 unscaledDeltaTime 사용
        shown = micOn ? Mathf.Max(level, shown - Time.unscaledDeltaTime * 1.5f) : 0f;

        int lit = MicMeterUI.HeightToBars(shown, bars.Length, bars.Length / 2);
        for (int i = 0; i < bars.Length; i++)
            bars[i].color = i >= lit ? off : i < bars.Length / 2 ? teal : gold;
    }
}
