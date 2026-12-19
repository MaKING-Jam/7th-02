using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CurtainCall.Clap;

/// <summary>
/// 스테이지 1~7에서 설정창을 쓸 수 있게 함. 화면 오른쪽 위 톱니바퀴 버튼과 기존 설정창(SettingsCanvas 프리팹)을 만듦.
/// 스테이지가 열릴 때마다 Resources/StageSettings 프리팹으로 자동 생성되므로 씬에 직접 놓을 필요 없음.
/// Esc 입력, 일시정지, 박수 막기는 SettingsWindow가 처리.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-10)] // SettingsWindow가 Esc를 확인하기 전에 막을지 정함
public class StageSettings : MonoBehaviour
{
    private const string PrefabName = "StageSettings";
    private const string ScenePrefix = "Stage"; // Stage1_Lobby ~ Stage7_MainStage
    private const char FirstStage = '1', LastStage = '7';

    [Tooltip("기존 설정창. 타이틀 화면과 같은 프리팹.")]
    [SerializeField] private SettingsWindow settingsPrefab;
    [SerializeField] private Button settingsButton;

    private SettingsWindow settings;
    private PlayerHealth health;
    private bool blocking; // 설정창을 이 스크립트가 막아 둔 상태인지

    // ---------- 자동 생성 ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        CreateIn(SceneManager.GetActiveScene()); // 에디터에서 스테이지 씬을 바로 실행한 경우
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive) return; // 위에 겹쳐 여는 박수 보정 화면은 무시
        CreateIn(scene);
    }

    private static void CreateIn(Scene scene)
    {
        if (!IsStage(scene.name)) return;

        StageSettings prefab = Resources.Load<StageSettings>(PrefabName);
        if (prefab == null)
        {
            Debug.LogWarning("StageSettings: Resources/StageSettings 프리팹이 없어 스테이지에서 설정창 사용 불가");
            return;
        }
        Instantiate(prefab).name = prefab.name;
    }

    private static bool IsStage(string sceneName) =>
        sceneName.Length > ScenePrefix.Length
        && sceneName.StartsWith(ScenePrefix, System.StringComparison.Ordinal)
        && sceneName[ScenePrefix.Length] >= FirstStage
        && sceneName[ScenePrefix.Length] <= LastStage;

    // ---------- 버튼 ----------

    private void Awake()
    {
        // 나중에 씬에 설정창을 직접 놓더라도 두 개가 되지 않게 함
        settings = FindObjectOfType<SettingsWindow>();
        if (settings == null) settings = Instantiate(settingsPrefab);

        settingsButton.onClick.AddListener(OpenSettings);
    }

    private void Start() => health = FindObjectOfType<PlayerHealth>();

    private void Update()
    {
        UpdateBlocking();
        settingsButton.gameObject.SetActive(CanOpen);
    }

    private void OnDestroy()
    {
        if (blocking) SettingsWindow.Blocked = false;
    }

    private static bool CanOpen => !SettingsWindow.Blocked && !ClapCalibration.IsOpen;

    private void OpenSettings()
    {
        if (CanOpen) settings.Open();
    }

    // 게임오버 화면이나 편지가 떠 있는 동안에는 설정창을 막음.
    // 편지도 게임을 멈추므로, 그 위에서 설정창을 닫으면 편지를 읽는 중에 게임이 다시 흐름
    private void UpdateBlocking()
    {
        bool gameOver = health != null && health.gameOverPanel != null && health.gameOverPanel.activeInHierarchy;
        bool readingLetter = LetterUI.I != null && LetterUI.I.IsOpen;
        bool shouldBlock = gameOver || readingLetter;
        if (shouldBlock == blocking) return;

        // 첫 적 대사처럼 다른 곳에서 이미 막았다면 건드리지 않음
        if (shouldBlock && SettingsWindow.Blocked) return;

        blocking = shouldBlock;
        SettingsWindow.Blocked = shouldBlock;
    }
}
