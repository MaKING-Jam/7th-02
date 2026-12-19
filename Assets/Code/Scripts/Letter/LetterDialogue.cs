using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

/// 주운 편지를 대사창(DialoguePanel)에 보여 준다. GameManager 프리팹에 붙인다.
/// 빈 줄로 나눈 문단마다 한 장씩 넘기고, 읽는 동안 게임 시간을 멈춘다.
public class LetterDialogue : MonoBehaviour
{
    [SerializeField] DialogueUI dialoguePrefab;
    [Tooltip("편지 글자 크기 (대사창 글자 크기의 %)")]
    [SerializeField, Range(30, 100)] int textSize = 80;
    [Tooltip("글자 양옆 여백 (화면 가로 1920 기준)")]
    [SerializeField, Min(0f)] float sideMargin = 120f;
    [Tooltip("대사창 위쪽에서 제목까지의 거리")]
    [SerializeField, Min(0f)] float topMargin = 28f;
    [SerializeField] Color titleColor = new Color(1f, 0.82f, 0.35f);

    static LetterDialogue instance;

    /// 편지를 읽는 중이면 true
    public static bool IsOpen => instance != null && instance.dialogue != null;

    DialogueUI dialogue;
    bool paused;

    void OnEnable()
    {
        if (instance == null) instance = this;
    }

    void OnDisable()
    {
        Close();
        if (instance == this) instance = null;
    }

    public static void Show(string title, string body)
    {
        if (instance != null && instance.dialogue == null) instance.Open(title, body);
    }

    void Open(string title, string body)
    {
        // 하트와 게임오버 화면이 있는 Canvas에 띄운다
        PlayerHealth health = FindObjectOfType<PlayerHealth>();
        if (dialoguePrefab == null || health == null || health.gameOverPanel == null)
        {
            Debug.LogWarning("LetterDialogue: 대사창 프리팹이나 Canvas가 없어 편지를 띄울 수 없음", this);
            return;
        }

        // 내용을 바꾸기 전에 원래 대사가 시작되지 않도록 꺼진 부모 아래에 만든다
        GameObject holder = new GameObject("LetterDialogueHolder");
        holder.SetActive(false);
        dialogue = Instantiate(dialoguePrefab, holder.transform, false);
        dialogue.lines = MakePages(title, body);
        dialogue.instantCharacters = title.Length + 1; // 제목과 줄바꿈은 타이핑하지 않고 계속 보여 줌

        paused = true;
        Time.timeScale = 0f;
        SettingsWindow.Blocked = true; // 설정창을 닫으면 시간이 다시 흐르므로 열리지 않게 막음

        dialogue.transform.SetParent(health.gameOverPanel.transform.parent, false);
        dialogue.gameObject.SetActive(true);
        FixTitlePosition();
        Destroy(holder);
        StartCoroutine(WaitForClose());
    }

    // 글자를 위쪽에 맞춰, 문단의 줄 수가 달라도 제목이 같은 자리에 있게 한다
    void FixTitlePosition()
    {
        TMP_Text text = dialogue.dialogueText;
        float panelHeight = ((RectTransform)dialogue.transform).rect.height;
        text.verticalAlignment = VerticalAlignmentOptions.Top;
        text.margin = new Vector4(0f, (text.rectTransform.rect.height - panelHeight) * 0.5f + topMargin, 0f, 0f);
    }

    string[] MakePages(string title, string body)
    {
        string header = $"<size={textSize}%><margin={sideMargin}><color=#{ColorUtility.ToHtmlStringRGB(titleColor)}>{title}</color>\n";
        var pages = new List<string>();
        foreach (string paragraph in body.Replace("\r", "").Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries))
            pages.Add(header + KeepWords(paragraph.Trim()));
        return pages.ToArray();
    }

    // 줄이 바뀔 때 단어 중간이 끊기지 않게 한다
    static string KeepWords(string text) => Regex.Replace(text, @"\S+", "<nobr>$0</nobr>");

    IEnumerator WaitForClose()
    {
        yield return new WaitUntil(() => dialogue == null || !dialogue.gameObject.activeSelf);
        Close();
    }

    void Close()
    {
        if (dialogue != null) Destroy(dialogue.gameObject);
        dialogue = null;

        if (!paused) return;
        paused = false;
        Time.timeScale = 1f;
        SettingsWindow.Blocked = false;
    }
}
