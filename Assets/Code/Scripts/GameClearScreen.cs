using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CurtainCall.Clap;

/// <summary>
/// 스테이지 클리어 연출. Exit가 GameClear 프리팹을 만들고 Play를 부르면 시작.
/// 막 내려옴 → 잠시 멈춤 → 다음 씬 → 막 올라가며 검은 화면에 제목 표시 → 제목이 사라지면 무대가 보이고 조작 시작.
/// 게임오버의 재시작은 PlayFromClosed로 부름. 막이 이미 내려와 있으므로 내려오는 단계를 건너뜀.
/// 막이 씬 전환을 덮어야 하므로 씬이 바뀌어도 남아 있다가, 연출이 끝나면 스스로 사라짐.
/// 연출 중에는 시간을 멈춰 플레이어, 적, 벽이 움직이지 않게 함.
/// </summary>
public class GameClearScreen : MonoBehaviour
{
    [Header("막")]
    [SerializeField] private RectTransform curtain;
    [SerializeField] private float curtainDownTime = 1f;    //내려오는 시간(초)
    [SerializeField] private float curtainUpTime = 1.5f;    //올라가는 시간(초)
    [SerializeField] private float curtainHoldTime = 1f;
    [SerializeField] private AudioSource curtainSound;      //막이 내려오고 올라갈 때 나는 소리

    [Header("새 스테이지 제목")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Image backdrop;                //제목 뒤의 검은 배경. 중앙의 Player와 글자가 겹치지 않게 가림
    [SerializeField] private float titleDelay = 0f;       //막이 올라가기 시작한 뒤 제목이 나오기까지(초)
    [SerializeField] private float titleFadeTime = 0.5f;    //나타나고 사라지는 시간(초)
    [SerializeField] private float titleHoldTime = 1.5f;    //제목이 보이는 시간(초)

    private string nextScene;
    private bool startClosed;   // 막이 이미 화면을 덮은 상태에서 시작 (게임오버 재시작)
    private bool clicked;
    private bool frozen;

    // 막이 이미 내려와 있을 때(게임오버 화면) 바로 씬을 바꾸고 막을 올림
    public void PlayFromClosed(string sceneName)
    {
        startClosed = true;
        Play(sceneName);
    }

    public void Play(string nextSceneName)
    {
        nextScene = nextSceneName;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += HandleSceneLoaded;
        Freeze();

        SetTitleAlpha(0f);
        backdrop.gameObject.SetActive(false);
        StartCoroutine(PlaySequence());
    }

    private IEnumerator PlaySequence()
    {
        // 1. 막이 내려오고 버튼 표시 (이미 내려와 있으면 그대로 덮어 둠)
        if (startClosed)
        {
            SetCurtain(0f);
        }
        else
        {
            yield return MoveCurtain(1f, 0f, curtainDownTime);
            yield return new WaitForSecondsRealtime(curtainHoldTime);
        }

        // 2. 막 뒤에서 다음 씬으로 바꿈
        yield return SceneManager.LoadSceneAsync(nextScene);
        yield return null;

        // 3. 막이 올라가면서 제목이 나타났다가 사라짐
        var stageTitle = FindObjectOfType<StageTitle>();
        if (stageTitle != null)
        {
            titleText.text = stageTitle.Title;
            backdrop.gameObject.SetActive(true);   // 막이 올라가도 무대 대신 검은 화면이 보이게
        }

        yield return MoveCurtain(0f, 1f, curtainUpTime);   // 막이 끝까지 올라갈 때까지 기다림

        if (stageTitle != null) // 타이틀 씬에는 스테이지 제목이 없음
        {
            yield return new WaitForSecondsRealtime(titleDelay);
            yield return FadeTitle(0f, 1f);
            yield return new WaitForSecondsRealtime(titleHoldTime);
            yield return FadeTitle(1f, 0f, true);   // 제목과 검은 배경이 함께 사라지며 무대 등장
        }

        // 4. 조작 시작. Space를 떼는 순간 박수가 나지 않도록 뗄 때까지 기다림
        while (Input.GetKey(KeyCode.Space)) yield return null;
        Destroy(gameObject);
    }

    // 새 씬의 설정 창이 Esc 막기를 풀어 놓으므로 다시 막음
    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => Freeze();

    private void Freeze()
    {
        frozen = true;
        Time.timeScale = 0f;
        ClapInput.Blocked = true;
        SettingsWindow.Blocked = true;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (!frozen) return;
        Time.timeScale = 1f;
        ClapInput.Blocked = false;
        SettingsWindow.Blocked = false;
    }

    // 높이 0이면 화면을 다 덮고, 1이면 화면 위로 완전히 올라감
    private IEnumerator MoveCurtain(float from, float to, float time)
    {
        curtainSound.Play();
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            SetCurtain(Mathf.SmoothStep(from, to, t / time));
            yield return null;
        }
        SetCurtain(to);
    }

    private void SetCurtain(float height) =>
        curtain.anchoredPosition = new Vector2(0f, curtain.rect.height * height);

    private IEnumerator FadeTitle(float from, float to, bool withBackdrop = false)
    {
        for (float t = 0f; t < titleFadeTime; t += Time.unscaledDeltaTime)
        {
            SetTitleAlpha(Mathf.Lerp(from, to, t / titleFadeTime));
            if (withBackdrop) backdrop.color = new Color(0f, 0f, 0f, titleText.alpha);
            yield return null;
        }
        SetTitleAlpha(to);
        if (withBackdrop) backdrop.gameObject.SetActive(false);
    }

    private void SetTitleAlpha(float alpha) => titleText.alpha = alpha;
}
