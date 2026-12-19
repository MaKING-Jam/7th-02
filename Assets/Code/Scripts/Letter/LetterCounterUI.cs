using System.Collections;
using TMPro;
using UnityEngine;

/// 화면 오른쪽 위 "편지 2/5". 편지 창을 닫으면 잠깐 커졌다 작아진다.
[RequireComponent(typeof(TMP_Text))]
public class LetterCounterUI : MonoBehaviour
{
    [SerializeField] float popScale = 1.6f;
    [SerializeField] float popDuration = 0.5f;

    TMP_Text label;
    Vector3 baseScale;
    int lastCount;

    void Awake()
    {
        label = GetComponent<TMP_Text>();
        baseScale = transform.localScale;
    }

    void OnEnable()
    {
        transform.localScale = baseScale;
        GameManager.LettersChanged += OnLettersChanged;
    }

    void OnDisable()
    {
        GameManager.LettersChanged -= OnLettersChanged;
    }

    void Start()
    {
        Refresh();
    }

    void OnLettersChanged()
    {
        int before = lastCount;
        Refresh();

        if (lastCount > before)
        {
            StopAllCoroutines();
            StartCoroutine(Pop());
        }
    }

    void Refresh()
    {
        lastCount = GameManager.I != null ? GameManager.I.LetterCount : 0;
        label.text = $"편지 {lastCount}/{GameManager.TotalLetters}";
    }

    IEnumerator Pop()
    {
        // 편지 창에 가려지지 않도록 닫힐 때까지 기다린다
        yield return null;
        while (LetterUI.I != null && LetterUI.I.IsOpen) yield return null;

        for (float t = 0f; t < popDuration; t += Time.unscaledDeltaTime)
        {
            float wave = Mathf.Sin(t / popDuration * Mathf.PI); // 0 → 1 → 0
            transform.localScale = baseScale * Mathf.Lerp(1f, popScale, wave);
            yield return null;
        }
        transform.localScale = baseScale;
    }
}
