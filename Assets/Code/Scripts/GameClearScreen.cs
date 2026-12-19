using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CurtainCall.Clap;

/// <summary>
/// 스테이지 클리어 연출. Exit가 GameClear 프리팹을 만들고 Play를 부르면 시작.
/// 막 내려옴 → "다음 무대" 버튼 → 다음 씬 → 막 올라가며 검은 화면에 제목 표시 → 제목이 사라지면 무대가 보이고 조작 시작.
/// 막이 씬 전환을 덮어야 하므로 씬이 바뀌어도 남아 있다가, 연출이 끝나면 스스로 사라짐.
/// 연출 중에는 시간을 멈춰 플레이어, 적, 벽이 움직이지 않게 함.
/// </summary>
public class GameClearScreen : MonoBehaviour
{
    [Header("막")]
    [SerializeField] private RectTransform curtain;
    [SerializeField] private float curtainDownTime = 1f;    //내려오는 시간(초)
    [SerializeField] private float curtainUpTime = 1.5f;    //올라가는 시간(초)
    [SerializeField] private AudioSource curtainSound;      //막이 내려오고 올라갈 때 나는 소리

    [Header("다음 무대 버튼")]
    [SerializeField] private Button nextButton;
    [SerializeField] private float buttonDelay = 0.5f;      //막이 내려온 뒤 버튼이 나오기까지(초)
    [SerializeField] private string titleScene = "Title";   //마지막 스테이지 다음에 가는 타이틀 씬 이름
    [SerializeField] private string titleButtonLabel = "타이틀 화면으로"; //타이틀로 갈 때의 버튼 글자

    [Header("새 스테이지 제목")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Image backdrop;                //제목 뒤의 검은 배경. 중앙의 Player와 글자가 겹치지 않게 가림
    [SerializeField] private float titleDelay = 0.5f;       //막이 올라가기 시작한 뒤 제목이 나오기까지(초)
    [SerializeField] private float titleFadeTime = 0.5f;    //나타나고 사라지는 시간(초)
    [SerializeField] private float titleHoldTime = 1.5f;    //제목이 보이는 시간(초)

    private string nextScene;
    private bool clicked;
    private bool frozen;

    public void Play(string nextSceneName, string buttonLabel = null)
    {
        nextScene = nextSceneName;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += HandleSceneLoaded;
        Freeze();

        if (nextScene == titleScene) buttonLabel = titleButtonLabel;
        if (buttonLabel != null) nextButton.GetComponentInChildren<TMP_Text>(true).text = buttonLabel;
        nextButton.gameObject.SetActive(false);
        nextButton.onClick.AddListener(() => clicked = true);
        SetTitleAlpha(0f);
        backdrop.gameObject.SetActive(false);
        StartCoroutine(PlaySequence());
    }

    private IEnumerator PlaySequence()
    {
        // 1. 막이 내려오고 버튼 표시
        yield return MoveCurtain(1f, 0f, curtainDownTime);
        yield return new WaitForSecondsRealtime(buttonDelay);
        nextButton.gameObject.SetActive(true);
        yield return new WaitUntil(() => clicked);
        nextButton.gameObject.SetActive(false);

        // 2. 막 뒤에서 다음 씬으로 바꿈
        yield return SceneManager.LoadSceneAsync(nextScene);
        yield return null;

        // 3. 막이 올라가면서 제목이 나타났다가 사라짐
        var stageTitle = FindObjectOfType<StageTitle>();
        if (stageTitle != null)
        {
            titleText.text = stageTitle.Title;
            backdrop.gameObject.SetActive(true);
        }
        var curtainUp = StartCoroutine(MoveCurtain(0f, 1f, curtainUpTime));
        if (stageTitle != null) // 타이틀 씬에는 스테이지 제목이 없음
        {
            yield return new WaitForSecondsRealtime(titleDelay);
            yield return FadeTitle(0f, 1f);
            yield return new WaitForSecondsRealtime(titleHoldTime);
            yield return FadeTitle(1f, 0f, true);
        }
        yield return curtainUp;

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
