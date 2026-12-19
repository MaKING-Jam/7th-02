using UnityEngine;

namespace CurtainCall.Clap
{
    /// <summary>퍼지는 링 하나. ClapRing 셰이더에 값을 넣어 그림. ClapWave와 ExitWave가 같이 사용.</summary>
    public sealed class WaveRing
    {
        const float MinRadius = 0.01f;

        static readonly int TravelId = Shader.PropertyToID("_Travel");
        static readonly int SpacingId = Shader.PropertyToID("_Spacing");
        static readonly int HalfWidthId = Shader.PropertyToID("_HalfWidth");

        readonly SpriteRenderer ring;
        readonly MaterialPropertyBlock lines = new MaterialPropertyBlock();
        readonly Color color;
        readonly float spreadSeconds;
        readonly float totalSeconds;

        /// <param name="totalSeconds">완전히 사라질 때까지의 시간. 퍼지는 시간 포함.</param>
        public WaveRing(SpriteRenderer prefab, Color color, Vector3 position, float maxRadius,
                        int lineCount, float lineWidth, float spreadSeconds, float totalSeconds)
        {
            this.color = color;
            this.spreadSeconds = spreadSeconds;
            this.totalSeconds = totalSeconds;

            // 부모의 크기나 좌우 뒤집기에 영향받지 않도록 자식으로 넣지 않고 위치만 따라감
            ring = Object.Instantiate(prefab, position, Quaternion.identity);
            ring.transform.localScale = Vector3.one * (maxRadius / ring.sprite.bounds.extents.x);

            // 링 크기는 최대 반경으로 고정하고, 그 안에서 선만 움직임 (ClapRing 셰이더)
            ring.GetPropertyBlock(lines);
            lines.SetFloat(SpacingId, 1f / lineCount);
            lines.SetFloat(HalfWidthId, lineWidth * 0.5f / Mathf.Max(maxRadius, MinRadius));
        }

        public int SortingOrder { set => ring.sortingOrder = value; }

        public void Draw(Vector3 position, float elapsed)
        {
            ring.transform.position = position;
            lines.SetFloat(TravelId, elapsed / spreadSeconds); // 1을 넘어도 계속 늘어나 선이 멈추지 않음
            ring.SetPropertyBlock(lines);
            ring.color = new Color(color.r, color.g, color.b, color.a * (1f - elapsed / totalSeconds));
        }

        public void Destroy()
        {
            if (ring != null) Object.Destroy(ring.gameObject);
        }
    }
}
