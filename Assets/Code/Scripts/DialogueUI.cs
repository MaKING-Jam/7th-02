using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using TMPro;
using CurtainCall.Clap;

public class DialogueUI : MonoBehaviour
{
    public TextMeshProUGUI dialogueText;   //대사가 표시될 텍스트
    [TextArea] public string[] lines;      //대사 목록. "루시앙: 대사"처럼 쓰면 이름이 위에 따로 표시됨
    public float typingSpeed = 0.05f;      //한 글자가 나오는 간격(초)

    [Header("대사 효과음 (글자가 나오는 동안 반복, 다 나오면 멈춤)")]
    [SerializeField] private AudioClip typingSound;
    [SerializeField, Range(0f, 1f)] private float typingVolume = 1f;

    [Header("말하는 사람 이름")]
    [SerializeField] private Color nameColor = new Color(1f, 0.82f, 0.35f);
    [SerializeField, Range(30, 100)] private int nameSize = 80;   //대사 글자 크기의 %
    [SerializeField, Min(0f)] private float nameTopMargin = 28f;  //대사창 위쪽에서 이름까지의 거리

    private static readonly Regex NamePattern = new Regex(@"^\s*([^:<>\n]{1,15}):\s+");   //줄 맨 앞의 "이름: "

    [System.NonSerialized] public int instantCharacters;   //줄마다 타이핑 없이 바로 보이는 앞 글자 수 (편지 제목)

    private bool hasName;      //지금 줄에 이름이 있음
    private bool nameLayout;   //이름에 맞춰 글자를 위쪽에 맞춘 상태
    private VerticalAlignmentOptions defaultAlignment;
    private Vector4 defaultMargin;

    private int lineIndex;
    private bool isTyping;
    private bool isClosing;
    private Coroutine typingCoroutine;
    private AudioSource typingSource;

    private PlayerMovement lockedPlayer;
    private readonly List<KeyboardClapSource> lockedKeyboards = new List<KeyboardClapSource>();
    private MicClapDetector lockedMic;
    private readonly List<EnemyAI> lockedEnemies = new List<EnemyAI>();

    void OnEnable()
    {
        LockInput();

        lineIndex = 0;
        isClosing = false;

        if (lines.Length == 0)
        {
            gameObject.SetActive(false);
            return;
        }

        ShowLine();
    }

    void OnDisable()
    {
        StopTypingSound();
        UnlockInput();
    }

    void Update()
    {
        if (isClosing)
        {
            if (!Input.anyKey)
                gameObject.SetActive(false);
            return;
        }

        if (!Input.anyKeyDown) return;

        if (isTyping)
        {
            StopCoroutine(typingCoroutine);
            dialogueText.maxVisibleCharacters = dialogueText.textInfo.characterCount;
            isTyping = false;
            StopTypingSound();
        }
        else
        {
            lineIndex++;

            if (lineIndex < lines.Length)
                ShowLine();
            else
                isClosing = true;
        }
    }

    void ShowLine()
    {
        typingCoroutine = StartCoroutine(TypeLine(lines[lineIndex]));
    }

    IEnumerator TypeLine(string line)
    {
        isTyping = true;

        int instant = instantCharacters;
        Match match = NamePattern.Match(line);
        hasName = match.Success;
        if (hasName)
        {
            string speaker = match.Groups[1].Value.Trim();
            line = $"<size={nameSize}%><color=#{ColorUtility.ToHtmlStringRGB(nameColor)}>{speaker}</color></size>\n{line.Substring(match.Length)}";
            instant = speaker.Length + 1;   // 이름과 줄바꿈은 타이핑하지 않음
        }
        UpdateNameLayout();

        dialogueText.text = line;
        dialogueText.maxVisibleCharacters = 0;
        dialogueText.ForceMeshUpdate();
        int total = dialogueText.textInfo.characterCount;

        StartTypingSound();
        for (int i = Mathf.Min(instant + 1, total); i <= total; i++)
        {
            dialogueText.maxVisibleCharacters = i;
            yield return new WaitForSecondsRealtime(typingSpeed);
        }

        isTyping = false;
        StopTypingSound();
    }

    // 화면 크기가 정해진 뒤의 대사창 높이를 쓰도록 매 프레임 맞춤
    void LateUpdate() => UpdateNameLayout();

    // 이름이 있는 줄은 위쪽에 맞춰 이름이 항상 같은 자리에 있게 하고, 없는 줄은 원래 위치로 되돌림
    void UpdateNameLayout()
    {
        if (hasName)
        {
            if (!nameLayout)
            {
                nameLayout = true;
                defaultAlignment = dialogueText.verticalAlignment;
                defaultMargin = dialogueText.margin;
                dialogueText.verticalAlignment = VerticalAlignmentOptions.Top;
            }
            float panelHeight = ((RectTransform)transform).rect.height;
            float top = (dialogueText.rectTransform.rect.height - panelHeight) * 0.5f + nameTopMargin;
            dialogueText.margin = new Vector4(defaultMargin.x, top, defaultMargin.z, 0f);
        }
        else if (nameLayout)
        {
            nameLayout = false;
            dialogueText.verticalAlignment = defaultAlignment;
            dialogueText.margin = defaultMargin;
        }
    }

    // 줄마다 처음부터 반복 재생. 설정창 효과음 음량을 따름
    void StartTypingSound()
    {
        if (typingSound == null) return;
        if (typingSource == null)
        {
            typingSource = gameObject.AddComponent<AudioSource>();
            typingSource.playOnAwake = false;
            typingSource.loop = true;
            typingSource.spatialBlend = 0f;
        }
        typingSource.Stop();
        typingSource.clip = typingSound;
        typingSource.volume = typingVolume * GameSettings.SfxVolume;
        typingSource.Play();
    }

    void StopTypingSound()
    {
        if (typingSource != null) typingSource.Stop();
    }

    void LockInput()
    {
        PlayerMovement movement = FindObjectOfType<PlayerMovement>();
        if (movement != null && movement.enabled)
        {
            movement.enabled = false;
            lockedPlayer = movement;
        }

        foreach (KeyboardClapSource keyboard in FindObjectsOfType<KeyboardClapSource>())
        {
            if (keyboard.enabled)
            {
                keyboard.enabled = false;
                lockedKeyboards.Add(keyboard);
            }
        }

        MicClapDetector mic = MicClapDetector.Instance;
        if (mic != null && mic.enabled)
        {
            mic.enabled = false;
            lockedMic = mic;
        }

        foreach (EnemyAI enemy in FindObjectsOfType<EnemyAI>())
        {
            if (enemy.enabled)
            {
                enemy.enabled = false;

                Rigidbody2D rb = enemy.GetComponent<Rigidbody2D>();
                if (rb != null) rb.velocity = Vector2.zero;

                lockedEnemies.Add(enemy);
            }
        }
    }

    void UnlockInput()
    {
        if (lockedPlayer != null)
        {
            lockedPlayer.enabled = true;
            lockedPlayer = null;
        }

        foreach (KeyboardClapSource keyboard in lockedKeyboards)
        {
            if (keyboard != null)
                keyboard.enabled = true;
        }
        lockedKeyboards.Clear();

        if (lockedMic != null)
        {
            lockedMic.enabled = true;
            lockedMic = null;
        }

        foreach (EnemyAI enemy in lockedEnemies)
        {
            if (enemy != null)
                enemy.enabled = true;
        }
        lockedEnemies.Clear();
    }

}