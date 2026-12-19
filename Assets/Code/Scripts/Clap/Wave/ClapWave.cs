using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 박수 파동. Player의 자식으로 넣어 사용.
    /// 박수를 치면 주변을 잠깐 밝히고, 링을 퍼뜨리고, 닿은 적에게 박수 위치를 알림. 벽에 막히지 않음.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ClapWave : MonoBehaviour
    {
        const float MinLightRadius = 0.01f;

        static readonly int TravelId = Shader.PropertyToID("_Travel");
        static readonly int SpacingId = Shader.PropertyToID("_Spacing");
        static readonly int HalfWidthId = Shader.PropertyToID("_HalfWidth");

        [Header("크기")]
        [Tooltip("한 칸의 크기 (유니티 단위).")]
        [SerializeField, Min(0.01f)] float cellSize = 1f;
        [Tooltip("약한 박수(세기 0.1)의 반경 (칸).")]
        [SerializeField, Min(0f)] float weakCells = 3f;
        [Tooltip("보통 박수(세기 0.55)의 반경 (칸). 세기가 이 사이면 반경도 사이값.")]
        [SerializeField, Min(0f)] float normalCells = 5f;
        [Tooltip("강한 박수(세기 1.0)의 반경 (칸).")]
        [SerializeField, Min(0f)] float strongCells = 8f;

        [Header("시간 (초)")]
        [Tooltip("최대 반경까지 퍼지는 시간.")]
        [SerializeField, Min(0.01f)] float spreadSeconds = 0.5f;
        [Tooltip("다 퍼진 뒤 밝게 유지되는 시간.")]
        [SerializeField, Min(0f)] float holdSeconds = 0.5f;
        [Tooltip("어두워지는 시간.")]
        [SerializeField, Min(0.01f)] float fadeSeconds = 0.5f;

        [Header("빛")]
        [SerializeField] Light2D waveLight;
        [SerializeField, Min(0f)] float lightIntensity = 1f;
        [Tooltip("반경 중 완전히 밝은 부분의 비율. 나머지는 가장자리로 갈수록 어두워짐.")]
        [SerializeField, Range(0f, 1f)] float brightPart = 0.8f;

        [Header("링")]
        [Tooltip("박수마다 하나씩 생기는 링. 바닥보다 위, 벽보다 아래에 보이도록 Order in Layer 설정.")]
        [SerializeField] SpriteRenderer ringPrefab;
        [Tooltip("한 번에 보이는 원 선 개수. 가운데에서 생겨 바깥으로 계속 움직임.")]
        [SerializeField, Range(1, 10)] int lineCount = 3;
        [Tooltip("원 선 두께 (유니티 단위).")]
        [SerializeField, Min(0.001f)] float lineWidth = 0.04f;

        [Header("적")]
        [Tooltip("박수 소리를 들을 적의 레이어.")]
        [SerializeField] LayerMask enemyLayer;

        readonly List<SpriteRenderer> rings = new List<SpriteRenderer>();
        Coroutine lightRoutine;

        /// <summary>박수 세기(0.1~1) → 파동 반경(칸). 약/보통/강 사이를 이어지는 값으로 계산.</summary>
        public static float StrengthToCells(float strength, float weak, float normal, float strong)
        {
            float t = Mathf.InverseLerp(ClapAnalyzer.MinStrength, 1f, strength);
            return t < 0.5f ? Mathf.Lerp(weak, normal, t * 2f)
                            : Mathf.Lerp(normal, strong, t * 2f - 1f);
        }

        void OnEnable()
        {
            waveLight.enabled = false;
            ClapInput.OnClap += HandleClap;
        }

        void OnDisable()
        {
            ClapInput.OnClap -= HandleClap;
            StopAllCoroutines();
            lightRoutine = null;
            if (waveLight != null) waveLight.enabled = false;
            foreach (var ring in rings)
                if (ring != null) Destroy(ring.gameObject);
            rings.Clear();
        }

        void HandleClap(float strength)
        {
            float maxRadius = StrengthToCells(strength, weakCells, normalCells, strongCells) * cellSize;

            // 링과 적 알림은 박수마다 따로, 빛은 하나를 같이 사용
            StartCoroutine(SpreadWave(maxRadius));
            if (lightRoutine != null) StopCoroutine(lightRoutine);
            lightRoutine = StartCoroutine(ShineLight(maxRadius));
        }

        // 일정한 속도로 퍼짐. 빛의 가장자리와 맨 앞 선이 함께 움직이도록 같이 사용
        float SpreadRatio(float elapsed) => Mathf.Clamp01(elapsed / spreadSeconds);

        // ---------- 빛 ----------

        IEnumerator ShineLight(float maxRadius)
        {
            // 연타 중이면 지금 밝은 범위에서 이어서 시작. 0부터 다시 커지며 깜빡이는 것 방지
            bool alreadyLit = waveLight.enabled;
            float startRadius = alreadyLit ? waveLight.pointLightOuterRadius : 0f;
            float startIntensity = alreadyLit ? waveLight.intensity : lightIntensity;

            for (float elapsed = 0f; elapsed < spreadSeconds; elapsed += Time.deltaTime)
            {
                float t = SpreadRatio(elapsed);
                float radius = Mathf.MoveTowards(startRadius, maxRadius, maxRadius * t); // 연타해도 퍼지는 속도는 그대로
                SetLight(radius, Mathf.Lerp(startIntensity, lightIntensity, t));
                waveLight.enabled = true;
                yield return null;
            }

            SetLight(maxRadius, lightIntensity);
            yield return new WaitForSeconds(holdSeconds);

            for (float elapsed = 0f; elapsed < fadeSeconds; elapsed += Time.deltaTime)
            {
                SetLight(maxRadius, lightIntensity * (1f - elapsed / fadeSeconds));
                yield return null;
            }

            waveLight.enabled = false;
            lightRoutine = null;
        }

        void SetLight(float radius, float intensity)
        {
            radius = Mathf.Max(radius, MinLightRadius);
            waveLight.pointLightOuterRadius = radius;
            waveLight.pointLightInnerRadius = radius * brightPart;
            waveLight.intensity = intensity;
        }

        // ---------- 링, 적 알림 ----------

        IEnumerator SpreadWave(float maxRadius)
        {
            Vector2 clapPosition = transform.position;
            var heard = new HashSet<IClapListener>();
            float totalSeconds = spreadSeconds + holdSeconds + fadeSeconds;

            // Player의 크기나 좌우 뒤집기에 영향받지 않도록 자식으로 넣지 않고 위치만 따라감
            var ring = Instantiate(ringPrefab, transform.position, Quaternion.identity);
            rings.Add(ring);
            Color ringColor = ring.color;
            ring.transform.localScale = Vector3.one * (maxRadius / ring.sprite.bounds.extents.x);

            // 링 크기는 최대 반경으로 고정하고, 그 안에서 선만 움직임 (ClapRing 셰이더)
            var lines = new MaterialPropertyBlock();
            ring.GetPropertyBlock(lines);
            lines.SetFloat(SpacingId, 1f / lineCount);
            lines.SetFloat(HalfWidthId, lineWidth * 0.5f / Mathf.Max(maxRadius, MinLightRadius));

            bool spreading = true;
            for (float elapsed = 0f; elapsed < totalSeconds; elapsed += Time.deltaTime)
            {
                ring.transform.position = transform.position;
                lines.SetFloat(TravelId, elapsed / spreadSeconds); // 1을 넘어도 계속 늘어나 선이 멈추지 않음
                ring.SetPropertyBlock(lines);
                ring.color = new Color(ringColor.r, ringColor.g, ringColor.b, ringColor.a * (1f - elapsed / totalSeconds));

                if (spreading)
                {
                    NotifyEnemies(maxRadius * SpreadRatio(elapsed), clapPosition, heard);
                    spreading = elapsed < spreadSeconds; // 최대 반경까지 확인한 뒤 끝냄
                }
                yield return null;
            }

            rings.Remove(ring);
            Destroy(ring.gameObject);
        }

        void NotifyEnemies(float radius, Vector2 clapPosition, HashSet<IClapListener> heard)
        {
            foreach (var hit in Physics2D.OverlapCircleAll(transform.position, radius, enemyLayer))
            {
                var listener = hit.GetComponentInParent<IClapListener>();
                if (listener != null && heard.Add(listener)) listener.OnHearClap(clapPosition);
            }
        }

        // 씬 화면에서 약/보통/강 반경 미리보기
        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.31f, 0.82f, 0.77f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, weakCells * cellSize);
            Gizmos.DrawWireSphere(transform.position, normalCells * cellSize);
            Gizmos.DrawWireSphere(transform.position, strongCells * cellSize);
        }
    }
}
