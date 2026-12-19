using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// 스테이지 왼쪽 아래의 "편지 2/5". 첫 편지를 얻기 전에는 화면 아래에 숨어 있다가 올라온다.
/// GameManager 프리팹 안에 있어서 씬마다 넣지 않아도 된다. 타이틀처럼 스테이지가 아닌 씬에서는 숨긴다.
public class LetterHud : MonoBehaviour
{
    [SerializeField] RectTransform panel;
    [SerializeField] TMP_Text label;
    [Tooltip("숨어 있을 때 아래로 내려가는 거리")]
    [SerializeField] float hideDistance = 120f;
    [SerializeField] float slideTime = 0.6f;
    [Tooltip("두 번째 편지부터 잠깐 커지는 크기와 시간(초)")]
    [SerializeField] float popScale = 1.3f;
    [SerializeField] float popTime = 0.4f;

    Vector2 shownPosition;
    int shownCount;
    Coroutine routine;

    void Awake()
    {
        shownPosition = panel.anchoredPosition;
        SetNow(0);
    }

    void OnEnable()
    {
        GameManager.LettersChanged += HandleLettersChanged;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    void OnDisable()
    {
        GameManager.LettersChanged -= HandleLettersChanged;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    static int Count => GameManager.I != null ? GameManager.I.LetterCount : 0;

    void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return; // 겹쳐 여는 박수 보정 화면은 무시
        SetNow(Count);
        panel.gameObject.SetActive(FindObjectOfType<StageTitle>() != null);
    }

    void HandleLettersChanged()
    {
        if (!panel.gameObject.activeSelf || Count <= shownCount)
        {
            SetNow(Count); // 재시작이나 새 게임으로 줄어들 때
            return;
        }

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(ShowNewCount());
    }

    IEnumerator ShowNewCount()
    {
        // 대사창에 가려지지 않도록 편지를 다 읽을 때까지 기다린다
        yield return null;
        yield return new WaitWhile(() => LetterDialogue.IsOpen);

        bool first = shownCount == 0;
        SetNow(Count);

        float time = first ? slideTime : popTime;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            if (first)
                panel.anchoredPosition = shownPosition + Vector2.down * (hideDistance * (1f - Mathf.SmoothStep(0f, 1f, t / time)));
            else
                panel.localScale = Vector3.one * Mathf.Lerp(1f, popScale, Mathf.Sin(t / time * Mathf.PI));
            yield return null;
        }
        SetNow(Count);
    }

    // 연출 없이 바로 맞춘다. 0장이면 숨긴다.
    void SetNow(int count)
    {
        shownCount = count;
        label.text = $"편지 {count}/{GameManager.TotalLetters}";
        panel.localScale = Vector3.one;
        panel.anchoredPosition = shownPosition + (count > 0 ? Vector2.zero : Vector2.down * hideDistance);
    }
}
