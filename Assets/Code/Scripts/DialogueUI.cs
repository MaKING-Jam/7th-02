using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class DialogueUI : MonoBehaviour
{
    public TextMeshProUGUI dialogueText;   //대사가 표시될 텍스트
    [TextArea] public string[] lines;      //대사 목록
    public float typingSpeed = 0.05f;      //한 글자가 나오는 간격(초)

    private int lineIndex;
    private bool isTyping;
    private Coroutine typingCoroutine;

    void OnEnable()
    {
        lineIndex = 0;

        if (lines.Length == 0)
        {
            gameObject.SetActive(false);
            return;
        }

        ShowLine();
    }

    void Update()
    {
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
                gameObject.SetActive(false);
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

        for (int i = 1; i <= total; i++)
        {
            dialogueText.maxVisibleCharacters = i;
            yield return new WaitForSeconds(typingSpeed);
        }

        isTyping = false;
    }
}