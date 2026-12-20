using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 진엔딩. 편지 5통과 유령 3명을 모두 모으고 탈출했을 때 재생.
/// 유령들의 커튼콜 인사 → 빛으로 사라짐 → 루시앙 체포 → 포스터 위로 막이 내려옴 → 마지막 대사.
/// </summary>
public class TrueEnding : EndingCutscene
{
    [Serializable]
    private class GhostActor
    {
        [Tooltip("유령 전체. 기준점이 발밑에 있어야 인사가 자연스러움.")]
        public CanvasGroup body;
        [Tooltip("유령 위에 겹친 같은 모양의 하얀 빛.")]
        public Graphic glow;
    }

    [Header("1. 커튼콜 인사")]
    [SerializeField] private Sprite stagePicture;
    [SerializeField] private GhostActor[] ghosts;
    [SerializeField] private float stageHoldTime = 1.5f;
    [SerializeField] private float bowTime = 1.6f;
    [Tooltip("인사할 때 세로로 줄어드는 정도.")]
    [SerializeField, Range(0f, 0.5f)] private float bowDepth = 0.14f;
    [SerializeField] private float afterBowTime = 0.6f;
    [SerializeField, TextArea] private string[] ghostLines =
    {
        "엘레나, 테오, 마리: 고마워. 우리가 받지 못한 박수였어.",
    };

    [Header("2. 빛으로 사라짐")]
    [SerializeField] private float glowTime = 1.2f;
    [SerializeField] private float vanishTime = 2f;
    [SerializeField] private float riseHeight = 130f;
    [Tooltip("한 명씩 늦게 시작하는 간격 (초).")]
    [SerializeField] private float ghostInterval = 0.5f;
    [SerializeField] private float emptyStageTime = 1f;
    [SerializeField] private float whiteTime = 1.5f;

    [Header("3. 루시앙 체포")]
    [SerializeField] private Sprite arrestPicture;
    [Tooltip("체포 장면부터 반복 재생. 막이 내려오기 시작하면 서서히 사라짐. 크기는 Siren 오브젝트의 Volume으로 조절.")]
    [SerializeField] private AudioSource sirenSound;
    [SerializeField, Min(0.01f)] private float sirenFadeTime = 1.5f;
    [Tooltip("사이렌을 처음 시작할 지점 (초). 지금 파일은 앞 0.55초가 무음.")]
    [SerializeField, Min(0f)] private float sirenStart = 0.55f;
    [Tooltip("반복할 구간 (초). 끝에 가까워지면 시작 지점의 소리를 겹쳐 끊김 없이 이어감. 지금 파일은 4.15초 뒤가 무음. 파일을 바꾸면 다시 맞추기.")]
    [SerializeField] private Vector2 sirenLoop = new Vector2(0.85f, 3.9f);
    [Tooltip("앞뒤 소리를 겹치는 시간 (초).")]
    [SerializeField, Min(0.01f)] private float sirenOverlap = 0.3f;
    [SerializeField] private float arrestShowTime = 1.5f;
    [SerializeField] private float arrestHoldTime = 2.5f;
    [Tooltip("포스터 위치 (1920x1080 그림의 중앙 기준).")]
    [SerializeField] private Vector2 posterFocus = new Vector2(352f, 40f);
    [SerializeField, Min(1f)] private float posterZoom = 1.9f;
    [SerializeField] private float posterZoomTime = 4f;
    [SerializeField] private float posterHoldTime = 0.5f;

    [Header("4. 막과 마지막 대사")]
    [Tooltip("막이 내려오기 시작한 뒤 박수갈채가 나오기까지 (초). Curtain Down Time과 같으면 막이 다 내려온 순간.")]
    [SerializeField, Min(0f)] private float applauseDelay = 4f;
    [Tooltip("박수갈채가 시작된 뒤 노래가 나오기까지 (초). 지금 박수갈채는 4.75초라 끝부분이 노래와 겹침.")]
    [SerializeField, Min(0f)] private float musicAfterApplause = 3f;
    [SerializeField, TextArea] private string[] lastLines =
    {
        "진짜 커튼콜은, 진실이 무대에 오를 때다.",
    };

    private float sirenFade = 1f; // 막이 내려오면 0까지 줄어듦

    protected override IEnumerator Play()
    {
        ShowPicture(stagePicture);
        yield return new WaitForSeconds(stageHoldTime);

        yield return Bow();
        yield return new WaitForSeconds(afterBowTime);
        yield return ShowDialogue(ghostLines);

        yield return VanishAll();
        yield return new WaitForSeconds(emptyStageTime);
        yield return CoverWith(Color.white, whiteTime);

        ShowPicture(arrestPicture);
        StartCoroutine(LoopSiren());
        yield return Uncover(arrestShowTime);
        yield return new WaitForSeconds(arrestHoldTime);
        yield return Zoom(posterFocus, posterZoom, posterZoomTime);
        yield return new WaitForSeconds(posterHoldTime);

        StartCoroutine(FadeOutSiren());
        StartCoroutine(PlayApplauseThenMusic());
        yield return LowerCurtain();
        yield return ShowDialogue(lastLines);
        yield return ShadeCurtain();
        yield return ShowEndingText();
    }

    // 발밑을 기준으로 살짝 눌렸다가 돌아옴
    private IEnumerator Bow()
    {
        Vector3[] sizes = Array.ConvertAll(ghosts, ghost => ghost.body.transform.localScale); // 씬에서 정한 크기
        for (float t = 0f; t < bowTime; t += Time.deltaTime)
        {
            float amount = (1f - Mathf.Cos(t / bowTime * Mathf.PI * 2f)) * 0.5f; // 0 → 1 → 0
            SetBow(sizes, amount);
            yield return null;
        }
        SetBow(sizes, 0f);
    }

    private void SetBow(Vector3[] sizes, float amount)
    {
        var scale = new Vector3(1f + bowDepth * 0.3f * amount, 1f - bowDepth * amount, 1f);
        for (int i = 0; i < ghosts.Length; i++) ghosts[i].body.transform.localScale = Vector3.Scale(sizes[i], scale);
    }

    private IEnumerator VanishAll()
    {
        Coroutine last = null;
        for (int i = 0; i < ghosts.Length; i++)
        {
            if (i > 0) yield return new WaitForSeconds(ghostInterval);
            last = StartCoroutine(Vanish(ghosts[i]));
        }
        yield return last;
    }

    // 하얗게 빛난 뒤 떠오르며 사라짐
    private IEnumerator Vanish(GhostActor ghost)
    {
        Color color = ghost.glow.color;
        for (float t = 0f; t < glowTime; t += Time.deltaTime)
        {
            color.a = Mathf.SmoothStep(0f, 1f, t / glowTime);
            ghost.glow.color = color;
            yield return null;
        }
        color.a = 1f;
        ghost.glow.color = color;
        if (ghost.body.TryGetComponent(out Image image)) image.enabled = false; // 흐려질 때 빛 아래로 몸이 비치지 않게 함

        AudioManager.PlayGhostVanish();
        var rect = (RectTransform)ghost.body.transform;
        Vector2 start = rect.anchoredPosition;
        for (float t = 0f; t < vanishTime; t += Time.deltaTime)
        {
            float progress = t / vanishTime;
            rect.anchoredPosition = start + Vector2.up * (riseHeight * progress);
            ghost.body.alpha = 1f - progress;
            yield return null;
        }
        ghost.body.alpha = 0f;
    }

    // 재생기 두 개를 번갈아 사용. 하나가 끝나기 전에 다른 하나를 겹쳐 시작해 무음 구간을 건너뜀
    private IEnumerator LoopSiren()
    {
        float volume = sirenSound.volume;
        AudioSource current = sirenSound;
        AudioSource next = Instantiate(sirenSound, sirenSound.transform.parent);
        StartSiren(current, sirenStart);

        while (sirenFade > 0f)
        {
            if (!next.isPlaying && current.time >= sirenLoop.y - sirenOverlap) StartSiren(next, sirenLoop.x);

            float blend = next.isPlaying ? Mathf.Clamp01((next.time - sirenLoop.x) / sirenOverlap) : 0f;
            current.volume = volume * sirenFade * Mathf.Sqrt(1f - blend);
            next.volume = volume * sirenFade * Mathf.Sqrt(blend);
            if (blend >= 1f)
            {
                current.Stop();
                (current, next) = (next, current);
            }
            yield return null;
        }
        current.Stop();
        next.Stop();
    }

    private static void StartSiren(AudioSource source, float time)
    {
        source.time = time;
        source.Play();
    }

    private IEnumerator FadeOutSiren()
    {
        for (float t = 0f; t < sirenFadeTime; t += Time.deltaTime)
        {
            sirenFade = 1f - t / sirenFadeTime;
            yield return null;
        }
        sirenFade = 0f;
    }

    private IEnumerator PlayApplauseThenMusic()
    {
        yield return new WaitForSeconds(applauseDelay);
        AudioManager.PlayTrueEndingApplause();
        yield return new WaitForSeconds(musicAfterApplause);
        AudioManager.PlayTrueEndingBgm();
    }
}
