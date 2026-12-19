using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GhostId { Elena, Theo, Marie }

/// 편지 수집과 진엔딩 조건을 관리한다. 씬이 바뀌어도 유지된다.
/// 모든 씬에 프리팹을 넣어 둬도 된다. 중복된 것은 스스로 사라진다.
[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    public const int TotalLetters = 5;
    public const int FinalLetterId = 5; // 마지막 편지. 1~4가 "이전 편지"
    public const int TotalGhosts = 3;

    public static GameManager I { get; private set; }

    /// 수집 개수가 바뀔 때마다 호출된다 (줍기, 되돌리기, 새 게임).
    public static event Action LettersChanged;

    // 현재 상태
    bool[] letters = new bool[TotalLetters];
    bool[] ghosts = new bool[TotalGhosts];
    bool trueLetterRead;

    // 스테이지 시작 때 복사해 둔 상태
    bool[] savedLetters = new bool[TotalLetters];
    bool[] savedGhosts = new bool[TotalGhosts];
    bool savedTrueLetterRead;

    // 편지함에서 다시 읽기 위한 내용 보관
    readonly string[] titles = new string[TotalLetters];
    readonly string[] bodies = new string[TotalLetters];

    public int LetterCount => CountTrue(letters);
    public int GhostCount => CountTrue(ghosts);

    /// 진엔딩 편지를 읽었는가 (= 유령을 모으는 목표가 열렸는가)
    public bool TrueLetterRead => trueLetterRead;

    /// 이전 편지 4장(1~4)을 모두 모았는가
    public bool HasAllPreviousLetters
    {
        get
        {
            for (int id = 1; id < FinalLetterId; id++)
                if (!HasLetter(id)) return false;
            return true;
        }
    }

    /// 진엔딩 조건. 탈출구에 닿는 순간 EndingExit가 확인한다.
    public bool CanSeeTrueEnding =>
        HasAllPreviousLetters && trueLetterRead && GhostCount == TotalGhosts;

    // 씬에 직접 놓지 않아도 게임을 켜면 Resources/GameManager 프리팹으로 한 번 만든다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void CreateOnStart()
    {
        if (I != null) return;
        GameManager prefab = Resources.Load<GameManager>("GameManager");
        if (prefab != null) Instantiate(prefab).name = prefab.name;
    }

    void Awake()
    {
        if (I != null && I != this)
        {
            Destroy(gameObject);
            return;
        }

        I = this;
        transform.SetParent(null); // DontDestroyOnLoad는 최상위 오브젝트에만 적용된다
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (I != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        I = null;
    }

    // 씬이 열릴 때 = 스테이지 시작. 이 시점의 상태를 복사해 둔다.
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        Time.timeScale = 1f;
        Array.Copy(letters, savedLetters, TotalLetters);
        Array.Copy(ghosts, savedGhosts, TotalGhosts);
        savedTrueLetterRead = trueLetterRead;
    }

    // ---------- 편지 ----------

    /// letterId는 1~5
    public void CollectLetter(int letterId, string title = "", string body = "")
    {
        if (!IsValid(letterId)) return;

        int i = letterId - 1;
        letters[i] = true;

        Debug.Log($"편지 수집: {LetterCount}/5");
        Debug.Log($"유령 집결 해금: {trueLetterRead}");

        titles[i] = title;
        bodies[i] = body;
        LettersChanged?.Invoke();
    }

    public bool HasLetter(int letterId) => IsValid(letterId) && letters[letterId - 1];
    public string GetTitle(int letterId) => IsValid(letterId) ? titles[letterId - 1] : "";
    public string GetBody(int letterId) => IsValid(letterId) ? bodies[letterId - 1] : "";

    bool IsValid(int letterId)
    {
        if (letterId >= 1 && letterId <= TotalLetters) return true;
        Debug.LogError($"잘못된 letterId: {letterId} (1~{TotalLetters}만 가능)");
        return false;
    }

    // ---------- 진엔딩 목표 ----------

    /// 진엔딩 편지를 읽었을 때 FinalLetter가 호출한다.
    public void MarkTrueLetterRead()
    {
        if (HasAllPreviousLetters) trueLetterRead = true;
    }

    /// 유령이 마지막 무대에 섰을 때 호출. 진엔딩 편지를 읽었는지는 CanSeeTrueEnding에서 따로 확인한다.
    public void GatherGhost(GhostId ghost)
    {
        ghosts[(int)ghost] = true;
        Debug.Log($"무대에 선 유령: {GhostCount}/{TotalGhosts}");
    }

    public bool HasGhost(GhostId ghost) => ghosts[(int)ghost];

    // ---------- 게임오버 / 재시작 ----------

    /// 이번 스테이지에서 얻은 편지와 유령만 취소한다. 게임오버가 되는 순간 호출.
    public void RevertStageLetters()
    {
        Array.Copy(savedLetters, letters, TotalLetters);
        Array.Copy(savedGhosts, ghosts, TotalGhosts);
        trueLetterRead = savedTrueLetterRead;
        LettersChanged?.Invoke();
    }

    /// 되돌린 뒤 현재 씬을 다시 시작한다. 재시작 버튼에 연결.
    public void RestartStage()
    {
        RevertStageLetters();
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// 기록을 전부 지운다. 타이틀에서 "새 게임"을 누를 때 호출.
    public void ResetAllLetters()
    {
        Array.Clear(letters, 0, TotalLetters);
        Array.Clear(savedLetters, 0, TotalLetters);
        Array.Clear(ghosts, 0, TotalGhosts);
        Array.Clear(savedGhosts, 0, TotalGhosts);
        trueLetterRead = savedTrueLetterRead = false;
        LettersChanged?.Invoke();
    }

    static int CountTrue(bool[] flags)
    {
        int count = 0;
        foreach (bool flag in flags)
            if (flag) count++;
        return count;
    }
}
