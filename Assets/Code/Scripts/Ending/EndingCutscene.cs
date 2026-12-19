using System.Collections;
using CurtainCall.Clap;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 엔딩 컷씬의 공통 부분. 장면 순서는 NormalEnding, TrueEnding에서 작성.
/// 스테이지 7에서 넘어오면 막이 다 올라간 뒤 시작, 씬만 따로 실행하면 바로 시작.
/// </summary>
public abstract class EndingCutscene : MonoBehaviour
{
    [Header("화면")]
    [Tooltip("장면 그림. 확대할 때 이 오브젝트를 키우고 옮김.")]
    [SerializeField] private Image picture;
    [Tooltip("화면 전체를 덮는 단색 그림. 하얘지거나 암전될 때 사용.")]
    [SerializeField] private Image cover;
    [Tooltip("마지막에 나오는 엔딩 이름과 편지 수.")]
    [SerializeField] private CanvasGroup endingText;
    [SerializeField, Min(0.01f)] private float endingTextFadeTime = 1f;

    [Header("마지막 막")]
    [SerializeField] private RectTransform curtain;
    [SerializeField] private AudioSource curtainSound;
    [SerializeField] private float curtainDownTime = 4f;
    [SerializeField] private float curtainHoldTime = 1f;
    [Tooltip("엔딩 이름이 잘 보이도록 막을 어둡게 하는 정도.")]
    [SerializeField, Range(0f, 1f)] private float curtainShade = 0.5f;
    [SerializeField] private float shadeTime = 1f;

    [Header("대사")]
    [SerializeField] private DialogueUI dialoguePrefab;

    [Header("끝난 뒤")]
    [SerializeField] private string titleScene = "Title";

    private void Awake()
    {
        SetCover(Color.clear);
        endingText.alpha = 0f;
    }

    private IEnumerator Start()
    {
        yield return new WaitWhile(() => FindObjectOfType<GameClearScreen>() != null);

        ClapInput.Blocked = true; // 사이렌 같은 효과음이 마이크에 들어가 박수로 인식되는 것 방지
        yield return Play();
        SceneManager.LoadScene(titleScene);
    }

    private void OnDestroy() => ClapInput.Blocked = false;

    /// <summary>장면 순서. 끝나면 타이틀로 이동.</summary>
    protected abstract IEnumerator Play();

    /// <summary>그림을 바꾸고 확대를 처음으로 되돌림.</summary>
    protected void ShowPicture(Sprite sprite)
    {
        picture.sprite = sprite;
        SetZoom(Vector2.zero, 1f);
    }

    /// <summary>처음 크기에서 focus(그림 중앙 기준 위치)가 화면 가운데로 오도록 천천히 확대.</summary>
    protected IEnumerator Zoom(Vector2 focus, float scale, float time)
    {
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            float progress = Mathf.SmoothStep(0f, 1f, t / time);
            SetZoom(focus * progress, Mathf.Lerp(1f, scale, progress));
            yield return null;
        }
        SetZoom(focus, scale);
    }

    private void SetZoom(Vector2 focus, float scale)
    {
        RectTransform rect = picture.rectTransform;
        Vector2 limit = rect.rect.size * (scale - 1f) * 0.5f; // 그림 가장자리 밖이 보이지 않는 범위
        Vector2 position = -focus * scale;
        position.x = Mathf.Clamp(position.x, -limit.x, limit.x);
        position.y = Mathf.Clamp(position.y, -limit.y, limit.y);

        rect.localScale = new Vector3(scale, scale, 1f);
        rect.anchoredPosition = position;
    }

    /// <summary>화면을 color로 서서히 덮음.</summary>
    protected IEnumerator CoverWith(Color color, float time)
    {
        Color from = cover.color.a > 0f ? cover.color : new Color(color.r, color.g, color.b, 0f);
        yield return FadeCover(from, color, time);
    }

    /// <summary>덮은 색을 서서히 걷음.</summary>
    protected IEnumerator Uncover(float time)
    {
        Color from = cover.color;
        yield return FadeCover(from, new Color(from.r, from.g, from.b, 0f), time);
    }

    private IEnumerator FadeCover(Color from, Color to, float time)
    {
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            SetCover(Color.Lerp(from, to, t / time));
            yield return null;
        }
        SetCover(to);
    }

    private void SetCover(Color color) => cover.color = color;

    /// <summary>막이 천천히 내려와 화면을 덮음.</summary>
    protected IEnumerator LowerCurtain()
    {
        SetCurtain(1f);
        curtain.gameObject.SetActive(true);
        curtainSound.Play();
        for (float t = 0f; t < curtainDownTime; t += Time.deltaTime)
        {
            SetCurtain(Mathf.SmoothStep(1f, 0f, t / curtainDownTime));
            yield return null;
        }
        SetCurtain(0f);
        yield return new WaitForSeconds(curtainHoldTime);
    }

    // 높이 0이면 화면을 다 덮고, 1이면 화면 위로 완전히 올라감
    private void SetCurtain(float height) =>
        curtain.anchoredPosition = new Vector2(0f, curtain.rect.height * height);

    /// <summary>내려온 막을 어둡게 함. 엔딩 이름을 띄우기 전에 사용.</summary>
    protected IEnumerator ShadeCurtain() => CoverWith(new Color(0f, 0f, 0f, curtainShade), shadeTime);

    /// <summary>기존 대사창으로 대사를 보여 주고 닫힐 때까지 기다림.</summary>
    protected IEnumerator ShowDialogue(string[] lines)
    {
        // 프리팹에 들어 있는 대사가 시작되지 않도록 꺼진 부모 아래에서 문구 교체
        var holder = new GameObject("DialogueHolder");
        holder.SetActive(false);
        DialogueUI dialogue = Instantiate(dialoguePrefab, holder.transform, false);
        dialogue.lines = lines;
        dialogue.transform.SetParent(transform, false);
        dialogue.gameObject.SetActive(true);
        Destroy(holder);

        yield return new WaitWhile(() => dialogue.gameObject.activeSelf);
        Destroy(dialogue.gameObject);
    }

    /// <summary>엔딩 이름을 보여 주고, 아무 키나 누르면 암전.</summary>
    protected IEnumerator ShowEndingText()
    {
        yield return FadeEndingText(0f, 1f);
        yield return new WaitUntil(() => Input.anyKeyDown);
        yield return FadeEndingText(1f, 0f);
        yield return CoverWith(Color.black, endingTextFadeTime);
    }

    private IEnumerator FadeEndingText(float from, float to)
    {
        for (float t = 0f; t < endingTextFadeTime; t += Time.deltaTime)
        {
            endingText.alpha = Mathf.Lerp(from, to, t / endingTextFadeTime);
            yield return null;
        }
        endingText.alpha = to;
    }
}
