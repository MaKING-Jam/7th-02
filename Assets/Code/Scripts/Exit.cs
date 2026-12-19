using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using CurtainCall.Clap;
using TMPro;

public class Exit : MonoBehaviour
{
    [Header("다음 씬")]
    [SerializeField] private string nextScene;         //다음 씬 이름
    [SerializeField] private GameClearScreen gameClear; //막과 다음 무대 버튼 연출 (GameClear 프리팹). 비우면 바로 넘어감

    [Header("엔딩 (마지막 스테이지만)")]
    [SerializeField] private bool isFinalExit;         //켜면 편지와 유령 조건에 따라 엔딩 씬으로 감
    [SerializeField] private string trueEndingScene = "TrueEnding";
    [SerializeField] private string normalEndingScene = "NormalEnding";

    [Header("박수 게이지")]
    [SerializeField] private GameObject gaugeRoot;        //게이지 전체
    [SerializeField] private Image gaugeFill;             //채워지는 부분
    [SerializeField] private float clapAmount = 0.08f;    //박수 1번에 오르는 양
    [SerializeField] private float decayPerSecond = 0.2f; //1초에 줄어드는 양
    
    [Header("안내 문구")]
    [SerializeField] private TMP_Text messageText;                     // 게이지 위 문구
    [SerializeField] private string guideMessage = "박수갈채를 치세요!";  // 게이지 중 문구
    [SerializeField] private string successMessage = "성공!";           // 성공 문구
    [SerializeField] private float successTime = 1f;                   // 성공 문구 표시 시간(초)

    private PlayerMovement player;
    private float gauge;
    private bool isClapping;   // 게이지 진행 중
    private bool isCleared;    // 이미 성공함

    private void Start()
    {
        gaugeRoot.SetActive(false);
        messageText.gameObject.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D c)
    {
        Debug.Log($"[Exit] 닿음: {c.name}, Tag: {c.tag}");
        if (isClapping || isCleared) return;
        if (!c.CompareTag("Player")) return;

        // 이동 막기
        player = c.GetComponentInParent<PlayerMovement>();
        if (player != null) player.enabled = false;

        // 게이지 시작
        gauge = 0f;
        gaugeFill.fillAmount = 0f;
        gaugeRoot.SetActive(true);

        messageText.text = guideMessage;
        messageText.gameObject.SetActive(true);

        isClapping = true;
        ClapInput.OnClap += HandleClap;   // 박수 신호 받기 시작
    }

    private void Update()
    {
        if (!isClapping) return;

        // 게이지가 계속 조금씩 줄어듦
        gauge = Mathf.Max(0f, gauge - decayPerSecond * Time.deltaTime);
        gaugeFill.fillAmount = gauge;
    }

    private void HandleClap(float strength)
    {
        if (!isClapping) return;

        gauge += clapAmount;

        if (gauge >= 1f)
        {
            gauge = 1f;
            gaugeFill.fillAmount = 1f;

            isClapping = false;
            isCleared = true;
            AudioManager.PlayDoor();
            ClapInput.OnClap -= HandleClap;

            StopEnemies();
            StartCoroutine(Clear());
        }
    }

    private void OnDisable()
    {
        ClapInput.OnClap -= HandleClap;   // 꺼지거나 씬이 바뀔 때 구독 해제
    }

    private IEnumerator Clear()
    {
        // 성공한 뒤에는 적에게 맞지 않게 함
        if (player != null && player.TryGetComponent(out Rigidbody2D body)) body.simulated = false;

        messageText.text = successMessage;
        yield return new WaitForSeconds(successTime);
        messageText.gameObject.SetActive(false);

        string scene = isFinalExit ? GetEndingScene() : nextScene;

        if (gameClear != null) Instantiate(gameClear).Play(scene);
        else SceneManager.LoadScene(scene);   // 다음 씬으로
    }

    // 진엔딩 조건은 GameManager.CanSeeTrueEnding 참고. 엔딩 씬이 아직 없으면 nextScene으로 감
    private string GetEndingScene()
    {
        bool isTrueEnding = GameManager.I != null && GameManager.I.CanSeeTrueEnding;
        string scene = isTrueEnding ? trueEndingScene : normalEndingScene;
        Debug.Log($"[Exit] 엔딩: {(isTrueEnding ? "진엔딩" : "노말 엔딩")}");
        if (Application.CanStreamedLevelBeLoaded(scene)) return scene;

        Debug.LogWarning($"[Exit] 엔딩 씬 '{scene}'이 Build Settings에 없어 '{nextScene}'으로 이동");
        return nextScene;
    }

    private void StopEnemies()
    {
        foreach (EnemyAI enemy in FindObjectsOfType<EnemyAI>())
        {
            enemy.enabled = false;

            Rigidbody2D rb = enemy.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = Vector2.zero;

            Collider2D col = enemy.GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
        }
    }
}