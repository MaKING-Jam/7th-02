using System.Collections;
using UnityEngine;

/// <summary>
/// 게임 전체에서 파동이 처음 적에게 닿았을 때 대사 출력. Enemy 프리팹에 붙여 사용.
/// 대사가 나오는 동안 게임 시간을 멈춰 적은 서 있고 박수 빛은 켜진 채로 유지.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyAI))]
public class FirstEnemyDialogue : MonoBehaviour
{
    [Tooltip("띄울 대사창. 문구는 이 프리팹의 Lines에서 수정.")]
    [SerializeField] private DialogueUI dialoguePrefab;
    [Tooltip("파동이 닿은 뒤 대사까지 기다리는 시간 (초). 빛이 퍼져 적이 잘 보일 때까지 필요. 0.5보다 길면 빛이 꺼지기 시작할 수 있음.")]
    [SerializeField, Min(0f)] private float delay = 0.4f;

    private static bool shown;

    private EnemyAI enemy;
    private Coroutine routine;
    private DialogueUI dialogue;
    private bool paused; // 이 스크립트가 게임을 멈춘 상태인지

    private void Awake() => enemy = GetComponent<EnemyAI>();

    private void OnEnable() => enemy.HeardClap += HandleHeardClap;

    private void OnDisable()
    {
        enemy.HeardClap -= HandleHeardClap;
        routine = null;
        EndDialogue(); // 대사 중 씬이 바뀌어도 게임이 멈춘 채 남지 않도록 처리
    }

    private void HandleHeardClap()
    {
        if (!shown && routine == null) routine = StartCoroutine(ShowDialogue());
    }

    private IEnumerator ShowDialogue()
    {
        yield return new WaitForSeconds(delay);

        if (CanShow(out Transform canvas))
        {
            shown = true;
            paused = true;
            Time.timeScale = 0f;
            SettingsWindow.Blocked = true; // 설정창을 닫으면 시간이 다시 흐르므로 열리지 않게 막음
            dialogue = Instantiate(dialoguePrefab, canvas, false);

            yield return new WaitUntil(() => dialogue == null || !dialogue.gameObject.activeSelf);
            EndDialogue();
        }
        routine = null;
    }

    private bool CanShow(out Transform canvas)
    {
        canvas = null;
        if (shown) return false; // 기다리는 동안 다른 적이 먼저 출력

        // 게임오버나 출구 박수 중. 다음 파동에 다시 확인
        PlayerMovement player = FindObjectOfType<PlayerMovement>();
        if (player == null || !player.enabled) return false;

        // 하트와 게임오버 화면이 있는 Canvas에 생성
        PlayerHealth health = FindObjectOfType<PlayerHealth>();
        if (health != null && health.hearts.Length > 0 && health.hearts[0] != null)
            canvas = health.hearts[0].canvas.rootCanvas.transform;
        if (canvas != null && dialoguePrefab != null) return true;

        Debug.LogWarning("FirstEnemyDialogue: 대사창 프리팹이나 Canvas가 없어 대사 출력 불가", this);
        return false;
    }

    private void EndDialogue()
    {
        if (dialogue != null) Destroy(dialogue.gameObject);
        dialogue = null;

        // 씬이 바뀔 때 대사창이 먼저 사라져도 시간은 다시 흐르게 함
        if (!paused) return;
        paused = false;
        Time.timeScale = 1f;
        SettingsWindow.Blocked = false;
    }

    /// <summary>대사를 본 기록 지우기. 게임을 켤 때와 타이틀에서 새 게임을 누를 때 호출.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetShown() => shown = false;
}
