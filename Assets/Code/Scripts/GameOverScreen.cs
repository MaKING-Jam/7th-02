using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameOverScreen : MonoBehaviour
{
    [Header("암전")]
    [SerializeField] private Image fadeImage;              // 화면을 덮는 검은 Image
    [SerializeField] private float fadeTime = 1f;          //암전 시간(초)
    [SerializeField, Range(0f, 1f)] private float fadeAlpha = 1f;   //최종 어두운 정도

    [Header("막")]
    [SerializeField] private RectTransform curtain;        //내려오는 막
    [SerializeField] private float curtainTime = 1f;       //내려오는 시간(초)
    [SerializeField] private AudioClip curtainClip;        //막이 내려올 때 소리 (막내림올림)

    [Header("문구와 버튼")]
    [SerializeField] private GameObject messageText;
    [SerializeField] private GameObject buttons;           //버튼 2개를 묶은 오브젝트
    [SerializeField] private float stepDelay = 0.5f;       //단계 사이 간격(초)

    [Header("재시작 연출")]
    [SerializeField] private GameClearScreen restartCurtain;   // GameClear 프리팹. 막이 올라가며 스테이지 이름을 보여줌. 비우면 바로 재시작

    [Header("씬")]
    [SerializeField] private string titleScene = "TitleScene";  // 타이틀 씬 이름(추후 수정)

    // 패널이 켜지는 순간(라이프 0) 자동으로 연출 시작
    private void OnEnable()
    {
        SetFadeAlpha(0f);
        curtain.anchoredPosition = new Vector2(0f, curtain.rect.height);
        messageText.SetActive(false);
        buttons.SetActive(false);

        StartCoroutine(PlaySequence());
    }

    private IEnumerator PlaySequence()
    {
        // 1. 화면 암전
        for (float t = 0f; t < fadeTime; t += Time.deltaTime)
        {
            SetFadeAlpha(fadeAlpha * (t / fadeTime));
            yield return null;
        }
        SetFadeAlpha(fadeAlpha);

        // 2. 위에서 막이 내려옴
        PlayCurtainSound();
        float startY = curtain.rect.height;
        for (float t = 0f; t < curtainTime; t += Time.deltaTime)
        {
            float progress = Mathf.SmoothStep(0f, 1f, t / curtainTime);   // 천천히 시작해서 천천히 멈춤
            curtain.anchoredPosition = new Vector2(0f, Mathf.Lerp(startY, 0f, progress));
            yield return null;
        }
        curtain.anchoredPosition = Vector2.zero;

        // 3. 문구 표시
        yield return new WaitForSeconds(stepDelay);
        messageText.SetActive(true);

        // 4. 버튼
        yield return new WaitForSeconds(stepDelay);
        buttons.SetActive(true);
    }

    // 스테이지 재시작 버튼
    public void RestartStage()
    {
        // 이 스테이지에서 얻은 편지와 유령만 취소하고, 이전 스테이지 것은 유지
        if (GameManager.I != null) GameManager.I.RevertStageLetters();

        string scene = SceneManager.GetActiveScene().name;
        buttons.SetActive(false);   // 연출 중 버튼을 다시 누르지 않게

        // 처음 들어올 때처럼 막이 올라가며 스테이지 이름을 보여준 뒤 시작
        if (restartCurtain != null) Instantiate(restartCurtain).PlayFromClosed(scene);
        else SceneManager.LoadScene(scene);   //현재 씬 다시 로드
    }

    // "타이틀 화면으로" 버튼
    public void GoToTitle()
    {
        SceneManager.LoadScene(titleScene);
    }

    // 효과음 볼륨은 설정 창의 효과음 음량을 따름
    private void PlayCurtainSound()
    {
        if (curtainClip == null) return;
        AudioSource source = GetComponent<AudioSource>();
        if (source == null)
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
        }
        source.PlayOneShot(curtainClip, GameSettings.SfxVolume);
    }

    private void SetFadeAlpha(float alpha)
    {
        Color color = fadeImage.color;
        color.a = Mathf.Clamp01(alpha);
        fadeImage.color = color;
    }
}