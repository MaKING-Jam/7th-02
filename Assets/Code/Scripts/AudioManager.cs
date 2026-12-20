using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using CurtainCall.Clap;

/// <summary>
/// 배경음악과 효과음 재생. 게임을 시작하면 Resources/AudioManager 프리팹으로 자동 생성되고 씬이 바뀌어도 유지.
/// 씬에 직접 놓을 필요 없음.
/// 새 효과음 추가: Sound 변수와 Play 함수를 한 줄씩 추가하고 프리팹 칸에 소리 파일 연결.
/// </summary>
[DisallowMultipleComponent]
public class AudioManager : MonoBehaviour
{
    [Serializable]
    private class Sound
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Header("재생기 (Bgm, Sfx 음량은 각 오브젝트의 AudioVolume이 설정창에 맞춤)")]
    [SerializeField] private AudioSource bgmSource;
    [Tooltip("일반 효과음 전부. 여러 소리를 겹쳐 재생.")]
    [SerializeField] private AudioSource sfxSource;
    [Tooltip("파동소리 전용. 새 박수마다 멈추고 처음부터 재생. 박수 세기에 따라 음량이 바뀌어 AudioVolume 없이 여기서 설정.")]
    [SerializeField] private AudioSource waveSource;
    [Tooltip("적이 따라오는 소리 전용. 반복 재생하다가 서서히 줄이므로 따로 필요.")]
    [SerializeField] private AudioSource chaseSource;

    [Header("배경음악 (크기는 Bgm 오브젝트의 Volume으로 조절)")]
    [SerializeField] private AudioClip bgm;
    [Tooltip("진엔딩의 마지막 박수갈채에 이어 한 번만 재생.")]
    [SerializeField] private AudioClip trueEndingBgm;
    [Tooltip("진엔딩 노래만의 음량 비율. Bgm 오브젝트 Volume과 설정창 음량에 곱해짐.")]
    [SerializeField, Range(0f, 1f)] private float trueEndingBgmVolume = 0.7f;
    [Tooltip("진엔딩 노래가 무음에서 원래 크기까지 커지는 시간 (초).")]
    [SerializeField, Min(0f)] private float trueEndingBgmFadeTime = 3f;
    [Tooltip("배경음악을 틀지 않을 씬 이름.")]
    [SerializeField] private string[] silentScenes = { "Prologue", "TrueEnding" };

    [Header("효과음")]
    [Tooltip("Space 모드에서만 재생. 마이크 모드에서는 스피커 소리가 다시 박수로 인식될 수 있어 생략.")]
    [SerializeField] private Sound clap;
    [SerializeField] private Sound wave;
    [Tooltip("파동소리에서 건너뛸 앞부분 (초). 지금 파일은 앞 1.1초가 무음이라 파동보다 늦게 들리는 것 방지. 파일을 바꾸면 다시 맞추기.")]
    [SerializeField, Min(0f)] private float waveSkipSeconds = 1.3f;
    [SerializeField] private Sound hurt;
    [Tooltip("다침소리가 끝난 뒤 마이크 박수를 더 무시하는 시간 (초). 스피커에서 나와 마이크로 들어오기까지 늦어지는 만큼 필요.")]
    [SerializeField, Min(0f)] private float hurtMicIgnoreExtra = 0.25f;
    [SerializeField] private Sound door;
    [SerializeField] private Sound paper;
    [SerializeField] private Sound breath;
    [Tooltip("프롤로그에서 박수 보정이 끝난 뒤 루시앙에게 보내는 환호.")]
    [SerializeField] private Sound lucienCheer;
    [Tooltip("프롤로그 맨 처음, 루시앙 노래 이미지와 함께 나오는 노래.")]
    [SerializeField] private Sound lucienSong;
    [Tooltip("진엔딩에서 유령이 한 명씩 사라질 때마다 재생.")]
    [SerializeField] private Sound ghostVanish;
    [Tooltip("진엔딩의 마지막 막이 다 내려온 뒤 노래보다 먼저 한 번 재생하는 박수갈채. 크기는 volume으로 조절.")]
    [SerializeField] private Sound trueEndingApplause;
    [Tooltip("가장 약한 박수의 음량 비율. 셀수록 1에 가까워짐.")]
    [SerializeField, Range(0f, 1f)] private float weakClapVolume = 0.4f;

    [Header("적이 따라오는 소리")]
    [SerializeField] private Sound chase;
    [Tooltip("반복할 구간의 시작 (초). 지금 파일은 앞부분이 거의 무음이라 건너뜀. 파일을 바꾸면 다시 맞추기.")]
    [SerializeField, Min(0f)] private float chaseLoopStart = 1f;
    [Tooltip("반복할 구간의 끝 (초). 여기까지 오면 시작으로 돌아감. 지금 파일은 9초부터 2초 정도 무음이라 그 앞까지만 사용.")]
    [SerializeField, Min(0f)] private float chaseLoopEnd = 8.5f;
    [Tooltip("적이 멈춘 뒤 소리가 사라지는 시간 (초). 그 전에 다시 따라오면 이어서 재생.")]
    [SerializeField, Min(0.01f)] private float chaseFadeSeconds = 1f;

    private const float ChaseFadeInSeconds = 0.2f;
    private const float ChaseTimeoutSeconds = 0.2f; // 이 시간 동안 KeepChase 호출이 없으면 적이 멈춘 것으로 봄

    private static AudioManager instance;
    private float lastChaseTime = float.NegativeInfinity;
    private float chaseFade;    // 0~1
    private bool chaseStopped;  // 게임오버. 씬을 다시 불러올 때까지 재생 안 함
    private Coroutine songFade; // 진엔딩 노래가 커지는 중
    private float songFullVolume;

    /// <summary>true면 박수를 쳐도 파동소리 생략. 파동이 보이지 않는 프롤로그 박수갈채용.</summary>
    public static bool WaveMuted { get; set; }

    /// <summary>적에게 맞았을 때.</summary>
    public static void PlayHurt() { if (instance != null) instance.PlayHurtSafely(); }

    /// <summary>출구가 열렸을 때.</summary>
    public static void PlayDoor() { if (instance != null) instance.PlaySfx(instance.door); }
    /// <summary>편지를 주웠을 때.</summary>
    public static void PlayPaper() { if (instance != null) instance.PlaySfx(instance.paper); }
    /// <summary>노멀엔딩에서 극장 밖으로 나갈 때의 숨소리.</summary>
    public static void PlayBreath() { if (instance != null) instance.PlaySfx(instance.breath); }
    /// <summary>
    /// 프롤로그에서 박수 보정이 끝난 뒤의 루시앙 환호. 재생 길이(초)를 돌려줌. 소리가 없으면 0.
    /// 스피커 소리가 박수로 잡히지 않도록 나는 동안 마이크 박수 무시.
    /// </summary>
    public static float PlayLucienCheer() => instance != null ? instance.PlayLong(instance.lucienCheer) : 0f;
    /// <summary>프롤로그 맨 처음의 루시앙 노래. 재생 길이(초)를 돌려줌. 소리가 없으면 0.</summary>
    public static float PlayLucienSong() => instance != null ? instance.PlayLong(instance.lucienSong) : 0f;
    /// <summary>진엔딩에서 유령 한 명이 사라지기 시작할 때.</summary>
    public static void PlayGhostVanish() { if (instance != null) instance.PlaySfx(instance.ghostVanish); }
    /// <summary>
    /// 진엔딩의 마지막 막이 다 내려왔을 때의 박수갈채.
    /// 스피커 박수가 마이크 박수로 잡히지 않도록 나는 동안 마이크 박수 무시.
    /// </summary>
    public static void PlayTrueEndingApplause() { if (instance != null) instance.PlayLong(instance.trueEndingApplause); }
    /// <summary>진엔딩 노래. 한 번만 재생하고 서서히 커짐.</summary>
    public static void PlayTrueEndingBgm() { if (instance != null) instance.PlayTrueEndingSong(); }
    /// <summary>적이 움직이는 동안 계속 호출. 호출이 멈추면 소리도 서서히 사라짐. 적이 여럿이어도 소리는 하나.</summary>
    public static void KeepChase() { if (instance != null) instance.lastChaseTime = Time.time; }

    /// <summary>게임오버 때 따라오는 소리 끄기. 씬을 다시 불러오면 풀림.</summary>
    public static void StopChase() { if (instance != null) instance.chaseStopped = true; }

    // BeforeSceneLoad에서 만들면 GameSettings.Load와 순서가 겹쳐 음량 연결이 끊길 수 있음
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;

        AudioManager prefab = Resources.Load<AudioManager>("AudioManager");
        if (prefab == null)
        {
            Debug.LogWarning("AudioManager: Resources/AudioManager 프리팹이 없어 소리 재생 불가");
            return;
        }
        instance = Instantiate(prefab);
        instance.name = prefab.name;
        DontDestroyOnLoad(instance.gameObject);
    }

    private void OnEnable()
    {
        ClapInput.OnClap += HandleClap;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        ClapInput.OnClap -= HandleClap;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Start()
    {
        UpdateBgm(SceneManager.GetActiveScene().name);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive) return; // 위에 겹쳐 여는 박수 보정 화면은 무시
        chaseStopped = false;
        // 이전 씬의 적이 남긴 기록 지우기. 재시작 연출 중엔 시간이 멈춰 있어 이게 남으면 따라오는 소리가 계속 남
        lastChaseTime = float.NegativeInfinity;
        UpdateBgm(scene.name);
    }

    // 같은 곡이 이미 재생 중이면 끊지 않고 이어감
    private void UpdateBgm(string sceneName)
    {
        StopSongFade();
        if (bgm == null || Array.IndexOf(silentScenes, sceneName) >= 0)
        {
            bgmSource.Stop();
            return;
        }
        if (bgmSource.isPlaying && bgmSource.clip == bgm) return;
        PlayBgm(bgm, true);
    }

    // PlayOneShot은 AudioVolume이 정하는 재생기 음량에 비율을 곱할 수 있음.
    // clip을 비워 두어야 다음 씬에서 UpdateBgm이 기본 배경음악으로 바꿔 줌 (PlayBgm의 Stop이 이 소리도 끔)
    private void PlayTrueEndingSong()
    {
        if (trueEndingBgm == null) return;
        StopSongFade();
        bgmSource.Stop();
        bgmSource.clip = null;
        songFullVolume = bgmSource.volume;
        songFade = StartCoroutine(FadeInSong());
        bgmSource.PlayOneShot(trueEndingBgm, trueEndingBgmVolume);
    }

    private IEnumerator FadeInSong()
    {
        for (float t = 0f; t < trueEndingBgmFadeTime; t += Time.deltaTime)
        {
            bgmSource.volume = songFullVolume * (t / trueEndingBgmFadeTime);
            yield return null;
        }
        bgmSource.volume = songFullVolume;
        songFade = null;
    }

    // 커지는 도중 씬이 바뀌어도 다음 배경음악이 작게 나오지 않도록 원래 크기로 되돌림
    private void StopSongFade()
    {
        if (songFade == null) return;
        StopCoroutine(songFade);
        songFade = null;
        bgmSource.volume = songFullVolume;
    }

    private void PlayBgm(AudioClip clip, bool loop)
    {
        bgmSource.Stop();
        bgmSource.clip = clip;
        bgmSource.loop = loop;
        bgmSource.Play();
    }

    private void HandleClap(float strength)
    {
        float scale = Mathf.Lerp(weakClapVolume, 1f, strength);
        if (!ClapInput.MicEnabled) PlaySfx(clap, scale);

        if (!WaveMuted) PlayWave(scale);
    }

    // PlayOneShot은 중간부터 재생할 수 없어 clip과 time 사용. 다시 부르면 처음부터 재생
    private void PlayWave(float scale)
    {
        if (wave.clip == null) return;
        waveSource.Stop();
        waveSource.clip = wave.clip;
        waveSource.volume = wave.volume * scale * GameSettings.SfxVolume;
        waveSource.time = waveSkipSeconds < wave.clip.length ? waveSkipSeconds : 0f;
        waveSource.Play();
    }

    private void Update()
    {
        bool chasing = !chaseStopped && Time.time - lastChaseTime < ChaseTimeoutSeconds;

        if (!chaseSource.isPlaying)
        {
            if (!chasing || chase.clip == null) return;
            chaseFade = 0f;
            chaseSource.clip = chase.clip;
            chaseSource.volume = 0f;
            chaseSource.time = ChaseStartTime;
            chaseSource.Play();
        }

        // 설정창이 열려 timeScale이 0이어도 줄어들도록 unscaledDeltaTime 사용
        float seconds = chasing ? ChaseFadeInSeconds : chaseFadeSeconds;
        chaseFade = Mathf.MoveTowards(chaseFade, chasing ? 1f : 0f, Time.unscaledDeltaTime / seconds);
        if (!chasing && chaseFade <= 0f)
        {
            chaseSource.Stop();
            return;
        }

        if (chaseLoopEnd > chaseLoopStart && chaseSource.time >= chaseLoopEnd) chaseSource.time = ChaseStartTime;
        chaseSource.volume = chase.volume * chaseFade * GameSettings.SfxVolume;
    }

    private float ChaseStartTime => chaseLoopStart < chase.clip.length ? chaseLoopStart : 0f;

    // 다침소리는 짧고 날카로워 박수로 잡히기 쉬우므로 나는 동안 마이크 박수 무시
    private void PlayHurtSafely()
    {
        if (hurt.clip == null) return;
        ClapInput.IgnoreMicFor(hurt.clip.length + hurtMicIgnoreExtra);
        PlaySfx(hurt);
    }

    private float PlayLong(Sound sound)
    {
        if (sound.clip == null) return 0f;
        ClapInput.IgnoreMicFor(sound.clip.length + hurtMicIgnoreExtra);
        PlaySfx(sound);
        return sound.clip.length;
    }

    private void PlaySfx(Sound sound, float scale = 1f)
    {
        if (sound.clip != null) sfxSource.PlayOneShot(sound.clip, sound.volume * scale);
    }
}
