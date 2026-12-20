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

    [Header("박수갈채")]
    [SerializeField] private PrologueApplause applausePrefab; //출구와 같은 박수 게이지 (PrologueApplause 프리팹). 비우면 생략

    [Header("눈 깜빡임")]
    [SerializeField] private Image fadeImage;             //화면을 덮는 검은 Image
    [SerializeField] private int blinkCount = 2;          //깜빡이는 횟수
    [SerializeField] private float blinkCloseTime = 0.25f;//눈 감는 시간(초)
    [SerializeField] private float blinkOpenTime = 0.4f;  //눈 뜨는 시간(초)
    [SerializeField] private float blinkInterval = 0.3f;  //뜬 상태로 있는 시간(초)
    [SerializeField] private float finalCloseTime = 1.5f; //마지막에 완전히 감기는 시간(초)
    [SerializeField] private float blinkClosedTime = 0.5f;
    [SerializeField] private float delayBeforeBlink = 1.5f;

    [Header("환호 화면 흔들림")]
    [SerializeField] private float shakeAmount = 0.08f;   //위아래로 흔들리는 거리(유닛)
    [SerializeField] private float shakeSpeed = 6f;       //1초에 흔들리는 횟수

    [Header("시작 노래")]
    [SerializeField] private Sprite songImage;            //노래가 나오는 동안 화면을 덮는 루시앙 노래 이미지
    [SerializeField] private float songFadeInTime = 1.5f; //노래 시작과 함께 이미지가 검은 화면에서 나타나는 시간(초)
    [SerializeField] private float songFadeTime = 2f;     //노래가 끝난 뒤 이미지가 사라지는 시간(초)

    private SongCover songCover;

    [Header("다음 씬")]
    [SerializeField] private string nextScene = "Stage1";

    private void Start()
    {
        SetFadeAlpha(0f);
        dialoguePanel.SetActive(false);

        // 카메라를 NPC에 맞춤
        Vector3 camPos = cam.transform.position;
        cam.transform.position = new Vector3(npc.position.x, npc.position.y, camPos.z);

        if (songImage != null)
        {
            songCover = SongCover.Create(fadeImage.canvas.rootCanvas.transform, songImage);
            SetFadeAlpha(1f); // 노래 이미지가 나타나기 전까지 프롤로그 장면을 가림
        }

        StartCoroutine(PlayPrologue());
    }

    // 0. 노래가 끝날 때까지 노래 이미지만 보여 주고, 끝나면 천천히 걷어 냄. 노래하는 동안의 효과는 SongCover가 맡음
    private IEnumerator PlaySong()
    {
        float songLength = AudioManager.PlayLucienSong();

        // 검은 화면에서 노래 이미지가 나타남
        SetFadeAlpha(1f);
        for (float t = 0f; t < songFadeInTime; t += Time.deltaTime)
        {
            songCover.Alpha = t / songFadeInTime;
            yield return null;
        }
        songCover.Alpha = 1f;
        SetFadeAlpha(0f);

        float rest = songLength - songFadeInTime;
        if (rest > 0f) yield return new WaitForSeconds(rest);

        for (float t = 0f; t < songFadeTime; t += Time.deltaTime)
        {
            songCover.Alpha = 1f - t / songFadeTime;
            yield return null;
        }
        Destroy(songCover.gameObject);
        songCover = null;
    }

    private IEnumerator PlayPrologue()
    {
        if (songCover != null) yield return PlaySong();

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

        // 4. 박수갈채 게이지를 채울 때까지 대기
        if (applausePrefab != null)
        {
            PrologueApplause applause = Instantiate(applausePrefab);
            yield return applause.Play();
            Destroy(applause.gameObject);
        }

        // 5. 루시앙 환호가 끝날 때까지 기다린 뒤 눈 깜빡임
        float cheerLength = AudioManager.PlayLucienCheer();
        if (cheerLength > 0f) yield return ShakeCamera(cheerLength);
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

    // 환호를 강조하려고 카메라를 위아래로 살짝 흔듦. 끝으로 갈수록 약해지고 원래 자리로 돌아옴
    private IEnumerator ShakeCamera(float time)
    {
        Vector3 origin = cam.transform.position;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            float strength = shakeAmount * (1f - t / time);
            float offset = Mathf.Sin(t * shakeSpeed * Mathf.PI * 2f) * strength;
            cam.transform.position = origin + new Vector3(0f, offset, 0f);
            yield return null;
        }
        cam.transform.position = origin;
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