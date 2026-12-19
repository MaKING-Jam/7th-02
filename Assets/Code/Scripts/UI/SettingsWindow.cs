using System.Collections;
using System.Collections.Generic;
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
    // 열려 있는 동안 true. 박수/Space 처리 쪽에서 이 값을 보고 무시하면 된다.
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

    [Header("보정 화면")]
    public GameObject calibrationPanel;
    public TMP_Text calibrationText;
    public Button calibrationCloseButton;
    public TMP_Text calibrationCloseText;

    [Header("타이틀 이동 확인")]
    public GameObject confirmPanel;
    public Button confirmYesButton;
    public Button confirmNoButton;

    [Header("설정")]
    public string titleSceneName = "Title";
    public float quietSeconds = 3f;
    public int clapCount = 5;
    public float clapTimeout = 20f;

    [Tooltip("보정 중 박수로 볼 최소 크기")]
    public float minClapLevel = 0.01f;

    [Header("색")]
    public Color teal = new Color(0.85f, 0.85f, 0.85f);
    public Color gold = new Color(0.88f, 0.73f, 0.36f);
    public Color off = new Color(0.2f, 0.21f, 0.27f);

    private Coroutine calibration;
    private float shown;

    // ---------- 박수 인식 스크립트와 닿는 곳은 이 두 줄뿐 ----------
    static bool MicReady =>
        MicClapDetector.Instance != null && MicClapDetector.Instance.IsRecording;
    static float MicLevel => MicClapDetector.Instance.CurrentLevel;
    // ----------------------------------------------------------------

    bool InTitle => SceneManager.GetActiveScene().name == titleSceneName;

    void Awake()
    {
        IsOpen = false;
        Blocked = false;
        window.SetActive(false);

        sensitivitySlider.onValueChanged.AddListener(v =>
        {
            GameSettings.Sensitivity = v;
            sensitivityValue.text = Mathf.RoundToInt(v).ToString();
        });
        bgmSlider.onValueChanged.AddListener(v => GameSettings.BgmVolume = v);
        sfxSlider.onValueChanged.AddListener(v => GameSettings.SfxVolume = v);

        inputModeButton.onClick.AddListener(() =>
        {
            GameSettings.UseMic = !GameSettings.UseMic;
            RefreshInputMode();
        });

        calibrateButton.onClick.AddListener(StartCalibration);
        calibrationCloseButton.onClick.AddListener(CloseCalibration);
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
        calibrationCloseButton.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    static void LinkPair(Button left, Button right)
    {
        left.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = right };
        right.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = left };
    }

    void OnDestroy()
    {
        // 창이 열린 채 씬이 바뀌어도 게임이 멈춘 상태로 남지 않게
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
        if (!IsOpen)
        {
            if (!InTitle && !Blocked) Open();
        }
        else if (calibrationPanel.activeSelf) CloseCalibration();
        else if (confirmPanel.activeSelf) CloseConfirm();
        else Close();
    }

    // ---------- 열기 / 닫기 ----------
    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        Time.timeScale = 0f;

        window.SetActive(true);
        calibrationPanel.SetActive(false);
        confirmPanel.SetActive(false);
        titleButton.gameObject.SetActive(!InTitle);

        sensitivitySlider.SetValueWithoutNotify(GameSettings.Sensitivity);
        sensitivityValue.text = Mathf.RoundToInt(GameSettings.Sensitivity).ToString();
        bgmSlider.SetValueWithoutNotify(GameSettings.BgmVolume);
        sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        RefreshInputMode();

        shown = 0f;
        Select(continueButton);
    }

    public void Close()
    {
        if (!IsOpen) return;
        StopCalibration();
        GameSettings.Save();
        Select(null);
        window.SetActive(false);
        IsOpen = false;
        Time.timeScale = 1f;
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

    void RefreshInputMode()
    {
        inputModeText.text = GameSettings.UseMic ? "마이크" : "Space";
    }

    static void Select(Selectable target)
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(target != null ? target.gameObject : null);
    }

    // ---------- 마이크 레벨 ----------
    void UpdateMeter()
    {
        bool micOn = GameSettings.UseMic && MicReady;
        calibrateButton.interactable = micOn;
        micStatus.text =
            micOn ? "금색까지 올라오면 박수로 인식돼요"
            : GameSettings.UseMic ? "마이크를 찾을 수 없어요. 연결과 권한을 확인해 주세요"
            : "Space 키로 박수를 쳐요";

        float level = 0f;
        if (micOn)
        {
            float threshold = GameSettings.ClapThreshold;
            float loud = Mathf.Max(threshold * 1.5f, GameSettings.LoudClapPeak);
            level = MicLevel < threshold
                ? Mathf.InverseLerp(0f, threshold, MicLevel) * 0.5f
                : 0.5f + Mathf.InverseLerp(threshold, loud, MicLevel) * 0.5f;
            if (level < 0.03f) level = 0f;
        }

        // timeScale이 0이므로 unscaledDeltaTime 사용
        shown = micOn ? Mathf.Max(level, shown - Time.unscaledDeltaTime * 1.5f) : 0f;

        int lit = Mathf.CeilToInt(shown * bars.Length);
        for (int i = 0; i < bars.Length; i++)
            bars[i].color = i >= lit ? off : i < bars.Length / 2 ? teal : gold;
    }

    // ---------- 박수 보정 ----------
    void StartCalibration()
    {
        StopCalibration();
        calibrationPanel.SetActive(true);
        calibrationCloseText.text = "취소";
        Select(null); // 보정 중 Space가 취소 버튼을 누르지 않게
        calibration = StartCoroutine(Calibrate());
    }

    void StopCalibration()
    {
        if (calibration != null) StopCoroutine(calibration);
        calibration = null;
    }

    void CloseCalibration()
    {
        StopCalibration();
        calibrationPanel.SetActive(false);
        Select(calibrateButton);
    }

    IEnumerator Calibrate()
    {
        // 1) 조용히: 주변 소음 측정 (버튼 클릭 소리가 섞이지 않게 잠깐 기다림)
        calibrationText.text = "잠시 조용히 해주세요";
        yield return new WaitForSecondsRealtime(0.5f);

        var quiet = new List<float>();
        for (float left = quietSeconds; left > 0f; left -= Time.unscaledDeltaTime)
        {
            if (!MicReady) { FinishCalibration("마이크 연결이 끊겼어요"); yield break; }
            quiet.Add(MicLevel);
            calibrationText.text = $"잠시 조용히 해주세요\n{Mathf.CeilToInt(left)}";
            yield return null;
        }
        quiet.Sort();
        float noise = quiet[(int)((quiet.Count - 1) * 0.95f)]; // 순간적으로 튄 값은 제외

        // 2) 박수: 매번 가장 컸던 값을 기록
        float trigger = Mathf.Max(noise * 3f, minClapLevel);
        float deadline = Time.unscaledTime + clapTimeout;
        var peaks = new List<float>();
        bool armed = true, measuring = false;
        float startedAt = 0f, peak = 0f;

        while (peaks.Count < clapCount)
        {
            float now = Time.unscaledTime;
            if (!MicReady) { FinishCalibration("마이크 연결이 끊겼어요"); yield break; }
            if (now > deadline)
            {
                FinishCalibration("박수를 충분히 듣지 못했어요\n마이크 가까이에서 다시 해주세요\n<size=70%>이전 보정값을 그대로 사용해요</size>");
                yield break;
            }

            float level = MicLevel;
            if (measuring)
            {
                peak = Mathf.Max(peak, level);
                if (now - startedAt >= 0.12f)
                {
                    peaks.Add(peak);
                    measuring = false;
                    armed = false;
                }
            }
            else if (!armed)
            {
                // 소리가 가라앉아야 다음 박수로 센다 (울림을 두 번 세지 않게)
                armed = level < trigger * 0.6f && now - startedAt > 0.25f;
            }
            else if (level > trigger)
            {
                measuring = true;
                startedAt = now;
                peak = level;
            }

            calibrationText.text = $"박수를 {clapCount}번 쳐주세요\n{peaks.Count} / {clapCount}";
            yield return null;
        }

        // 3) 중간값을 내 박수 크기로 저장
        peaks.Sort();
        GameSettings.SaveCalibration(noise, peaks[peaks.Count / 2]);
        FinishCalibration("보정 완료!");
    }

    void FinishCalibration(string message)
    {
        calibration = null;
        calibrationText.text = message;
        calibrationCloseText.text = "확인";
        Select(calibrationCloseButton);
    }
}
