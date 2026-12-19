using System.Collections.Generic;
using UnityEngine;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 출구 방향 표시. Exit의 자식으로 넣어 사용.
    /// 박수를 치면 출구 위치에 작은 링을 퍼뜨림. 출구가 화면 밖이면 그쪽 화면 끝에 반원이나 1/4원으로 표시.
    /// 표시만 담당. 주변을 밝히거나 적을 부르지 않음.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)] // CameraFollow가 카메라를 옮긴 뒤에 위치 계산. 화면 끝에서 떨리는 것 방지
    public sealed class ExitWave : MonoBehaviour
    {
        [Header("모양")]
        [SerializeField] SpriteRenderer ringPrefab;
        [SerializeField] Color color = new Color(1f, 200f / 255f, 50f / 255f, 0.8f); // FFC832
        [Tooltip("링의 반경 (유니티 단위). 박수 세기와 상관없이 고정.")]
        [SerializeField, Min(0.01f)] float radius = 2f;
        [Tooltip("한 번에 보이는 원 선 개수.")]
        [SerializeField, Range(1, 10)] int lineCount = 3;
        [Tooltip("원 선 두께 (유니티 단위).")]
        [SerializeField, Min(0.001f)] float lineWidth = 0.04f;

        [Header("시간 (초)")]
        [Tooltip("최대 반경까지 퍼지는 시간.")]
        [SerializeField, Min(0.01f)] float spreadSeconds = 0.5f;
        [Tooltip("사라질 때까지의 전체 시간. 퍼지는 시간 포함.")]
        [SerializeField, Min(0.01f)] float totalSeconds = 1.5f;

        [Header("그리는 순서 (Order in Layer)")]
        [Tooltip("출구가 화면 안에 있을 때. 벽보다 작게.")]
        [SerializeField] int onScreenOrder = -5;
        [Tooltip("출구가 화면 밖이라 화면 끝에 표시할 때. 벽보다 크게.")]
        [SerializeField] int offScreenOrder = 10;

        sealed class Wave
        {
            public WaveRing Ring;
            public float Elapsed;
        }

        readonly List<Wave> waves = new List<Wave>();

        /// <summary>
        /// 출구 위치를 화면 범위 안으로 제한. 화면 안이면 그대로,
        /// 한 방향만 벗어나면 변 위(반원), 두 방향 모두 벗어나면 꼭짓점(1/4원).
        /// </summary>
        /// <param name="halfSize">화면 가로, 세로 길이의 절반.</param>
        public static Vector2 ClampToScreen(Vector2 target, Vector2 cameraCenter, Vector2 halfSize)
        {
            return new Vector2(
                Mathf.Clamp(target.x, cameraCenter.x - halfSize.x, cameraCenter.x + halfSize.x),
                Mathf.Clamp(target.y, cameraCenter.y - halfSize.y, cameraCenter.y + halfSize.y));
        }

        void OnEnable() => ClapInput.OnClap += HandleClap;

        void OnDisable()
        {
            ClapInput.OnClap -= HandleClap;
            foreach (var wave in waves) wave.Ring.Destroy();
            waves.Clear();
        }

        void HandleClap(float strength)
        {
            var wave = new Wave
            {
                Ring = new WaveRing(ringPrefab, color, transform.position, radius,
                                    lineCount, lineWidth, spreadSeconds, totalSeconds)
            };
            waves.Add(wave);
            Draw(wave, FindPosition(out int order), order);
        }

        void LateUpdate()
        {
            if (waves.Count == 0) return;

            Vector3 position = FindPosition(out int order);
            for (int i = waves.Count - 1; i >= 0; i--)
            {
                var wave = waves[i];
                if (wave.Elapsed >= totalSeconds)
                {
                    wave.Ring.Destroy();
                    waves.RemoveAt(i);
                    continue;
                }
                Draw(wave, position, order);
                wave.Elapsed += Time.deltaTime;
            }
        }

        static void Draw(Wave wave, Vector3 position, int order)
        {
            wave.Ring.SortingOrder = order;
            wave.Ring.Draw(position, wave.Elapsed);
        }

        Vector3 FindPosition(out int order)
        {
            Vector3 exit = transform.position;
            order = onScreenOrder;

            var cam = Camera.main;
            if (cam == null) return exit;

            var halfSize = new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize);
            Vector2 shown = ClampToScreen(exit, cam.transform.position, halfSize);
            if (shown != (Vector2)exit) order = offScreenOrder;
            return new Vector3(shown.x, shown.y, exit.z);
        }

        // 씬 화면에서 링 크기 미리보기
        void OnDrawGizmosSelected()
        {
            Gizmos.color = color;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
