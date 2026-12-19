using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using CurtainCall.Clap;

public class DialogueUI : MonoBehaviour
{
    public TextMeshProUGUI dialogueText;   //대사가 표시될 텍스트
    [TextArea] public string[] lines;      //대사 목록
    public float typingSpeed = 0.05f;      //한 글자가 나오는 간격(초)

    [System.NonSerialized] public int instantCharacters;   //줄마다 타이핑 없이 바로 보이는 앞 글자 수 (편지 제목)

    private int lineIndex;
    private bool isTyping;
    private bool isClosing;
    private Coroutine typingCoroutine;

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

        dialogueText.text = line;
        dialogueText.maxVisibleCharacters = 0;
        dialogueText.ForceMeshUpdate();
        int total = dialogueText.textInfo.characterCount;

        for (int i = Mathf.Min(instantCharacters + 1, total); i <= total; i++)
        {
            dialogueText.maxVisibleCharacters = i;
            yield return new WaitForSecondsRealtime(typingSpeed);
        }

        isTyping = false;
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