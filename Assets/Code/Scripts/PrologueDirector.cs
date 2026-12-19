using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using CurtainCall.Clap;

public class PrologueDirector : MonoBehaviour
{
    [Header("카메라")]
    [SerializeField] private Camera cam;
    [SerializeField] private Transform npc;
    [SerializeField] private Transform player;
    [SerializeField] private float startDelay = 1f;       //시작 후 대사까지 대기(초)
    [SerializeField] private float cameraMoveTime = 2f;   //카메라가 내려오는 시간(초)

    [Header("대사")]
    [SerializeField] private GameObject dialoguePanel;    //DialogueUI가 붙은 대사창

    [Header("눈 깜빡임")]
    [SerializeField] private Image fadeImage;             //화면을 덮는 검은 Image
    [SerializeField] private int blinkCount = 2;          //깜빡이는 횟수
    [SerializeField] private float blinkCloseTime = 0.25f;//눈 감는 시간(초)
    [SerializeField] private float blinkOpenTime = 0.4f;  //눈 뜨는 시간(초)
    [SerializeField] private float blinkInterval = 0.3f;  //뜬 상태로 있는 시간(초)
    [SerializeField] private float finalCloseTime = 1.5f; //마지막에 완전히 감기는 시간(초)
    [SerializeField] private float blinkClosedTime = 0.5f;
    [SerializeField] private float delayBeforeBlink = 1.5f;

    [Header("다음 씬")]
    [SerializeField] private string nextScene = "Stage1";

    private void Start()
    {
        SetFadeAlpha(0f);
        dialoguePanel.SetActive(false);

        // 카메라를 NPC에 맞춤
        Vector3 camPos = cam.transform.position;
        cam.transform.position = new Vector3(npc.position.x, npc.position.y, camPos.z);

        StartCoroutine(PlayPrologue());
    }

    private IEnumerator PlayPrologue()
    {
        yield return new WaitForSeconds(startDelay);

        // 1. 대사 - 대사창이 마지막 줄 뒤에 꺼질 때까지 대기
        dialoguePanel.SetActive(true);
        yield return new WaitUntil(() => !dialoguePanel.activeSelf);

        // 2. 카메라가 Player 쪽으로 천천히 내려옴
        Vector3 from = cam.transform.position;
        Vector3 to = new Vector3(player.position.x, player.position.y, from.z);
        for (float t = 0f; t < cameraMoveTime; t += Time.deltaTime)
        {
            float progress = Mathf.SmoothStep(0f, 1f, t / cameraMoveTime);
            cam.transform.position = Vector3.Lerp(from, to, progress);
            yield return null;
        }
        cam.transform.position = to;

        // 3. 박수 보정
        bool calibrationDone = false;
        ClapCalibration.Open(micOn =>
        {
            ClapInput.MicEnabled = micOn;
            calibrationDone = true;
        });
        yield return new WaitUntil(() => calibrationDone);
        yield return new WaitForSeconds(delayBeforeBlink);

        for (int i = 0; i < blinkCount; i++)
        {
            yield return Fade(0f, 1f, blinkCloseTime);          // 감기
            yield return new WaitForSeconds(blinkClosedTime);   // 감은 채로 대기
            yield return Fade(1f, 0f, blinkOpenTime);           // 완전히 뜨기
            yield return new WaitForSeconds(blinkInterval);
        }
        yield return Fade(0f, 1f, finalCloseTime);

        SceneManager.LoadScene(nextScene);
    }

    private IEnumerator Fade(float from, float to, float time)
    {
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            SetFadeAlpha(Mathf.Lerp(from, to, t / time));
            yield return null;
        }
        SetFadeAlpha(to);
    }

    private void SetFadeAlpha(float alpha)
    {
        Color color = fadeImage.color;
        color.a = Mathf.Clamp01(alpha);
        fadeImage.color = color;
    }
}