using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using CurtainCall.Clap;
using TMPro;

/// <summary>
/// 프롤로그의 박수갈채 게이지. 출구(Exit)와 같은 규칙으로 채우고, 문소리와 씬 이동은 없음.
/// PrologueDirector가 PrologueApplause 프리팹을 만들어 Play 실행.
/// </summary>
public class PrologueApplause : MonoBehaviour
{
    [Header("박수 게이지 (출구와 같은 값)")]
    [SerializeField] private Image gaugeFill;
    [Tooltip("박수 1번에 오르는 양.")]
    [SerializeField] private float clapAmount = 0.1f;
    [Tooltip("1초에 줄어드는 양.")]
    [SerializeField] private float decayPerSecond = 0.1f;

    [Header("안내 문구")]
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private string guideMessage = "박수갈채를 치세요!";
    [SerializeField] private string successMessage = "성공!";
    [Tooltip("성공 문구 표시 시간 (초).")]
    [SerializeField] private float successTime = 1f;

    [Header("못 채웠을 때")]
    [Tooltip("이 시간(초)이 지나면 다 못 채워도 다음으로 진행. 프롤로그에는 설정창이 없어 박수 인식이 안 되면 갇히는 것 방지용. 0이면 계속 대기.")]
    [SerializeField, Min(0f)] private float maxWaitSeconds = 30f;

    private float gauge;

    private void OnEnable()
    {
        ClapInput.OnClap += HandleClap;
        AudioManager.WaveMuted = true; // 프롤로그에는 파동이 없으므로 파동소리 끄기
    }

    private void OnDisable()
    {
        ClapInput.OnClap -= HandleClap;
        AudioManager.WaveMuted = false;
    }

    /// <summary>게이지를 다 채우고 성공 문구가 끝날 때까지 진행.</summary>
    public IEnumerator Play()
    {
        gauge = 0f;
        gaugeFill.fillAmount = 0f;
        messageText.text = guideMessage;

        float waited = 0f;
        while (gauge < 1f)
        {
            if (maxWaitSeconds > 0f && waited >= maxWaitSeconds) yield break;
            yield return null;
            waited += Time.deltaTime;
            if (gauge >= 1f) break; // 다 채운 프레임에 다시 줄어드는 것 방지

            gauge = Mathf.Max(0f, gauge - decayPerSecond * Time.deltaTime);
            gaugeFill.fillAmount = gauge;
        }

        gaugeFill.fillAmount = 1f;
        messageText.text = successMessage;
        yield return new WaitForSeconds(successTime);
    }

    private void HandleClap(float strength) => gauge += clapAmount;
}
