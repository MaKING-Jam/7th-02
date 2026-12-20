using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 프롤로그 맨 처음, 루시앙이 노래하는 동안 화면을 덮는 이미지.
/// 노래하는 동안 이미지가 천천히 커지고, 무대 조명처럼 밝기가 은은하게 흔들리고, 금색 반짝이가 떠다님.
/// PrologueDirector가 실행 중에 만듦. 씬에 직접 놓을 필요 없음. 전체 투명도는 Alpha로 조절.
/// </summary>
public class SongCover : MonoBehaviour
{
    private const float ZoomPerSecond = 0.004f; // 1초에 커지는 비율. 노래 17초 동안 약 7%
    private const float MaxZoom = 1.08f;
    private const float FlickerDepth = 0.12f;   // 가장 어두울 때 줄어드는 밝기
    private const int SparkleCount = 28;
    private const float SparkleMinSize = 10f;
    private const float SparkleMaxSize = 26f;
    private static readonly Color SparkleColor = new Color(1f, 0.85f, 0.45f);

    private struct Sparkle
    {
        public RectTransform rect;
        public Image image;
        public Vector2 position;  // 화면 비율 (0~1)
        public float rise;        // 1초에 올라가는 거리 (화면 비율)
        public float sway;        // 좌우로 흔들리는 폭 (화면 비율)
        public float twinkleSpeed;
        public float phase;
    }

    private CanvasGroup group;
    private RectTransform imageRect;
    private Image image;
    private Sparkle[] sparkles;
    private float time;

    public float Alpha
    {
        get => group.alpha;
        set => group.alpha = Mathf.Clamp01(value);
    }

    public static SongCover Create(Transform canvas, Sprite sprite)
    {
        RectTransform root = NewRect("SongCover", canvas);
        root.SetAsLastSibling();

        SongCover cover = root.gameObject.AddComponent<SongCover>();
        cover.group = root.gameObject.AddComponent<CanvasGroup>();
        cover.group.alpha = 0f;
        cover.group.blocksRaycasts = false;
        cover.group.interactable = false;

        cover.imageRect = NewRect("Image", root);
        cover.image = cover.imageRect.gameObject.AddComponent<Image>();
        cover.image.sprite = sprite;
        cover.image.raycastTarget = false;

        cover.CreateSparkles(NewRect("Sparkles", root));
        return cover;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    private void CreateSparkles(RectTransform area)
    {
        Sprite sprite = CreateSparkleSprite();
        sparkles = new Sparkle[SparkleCount];
        for (int i = 0; i < SparkleCount; i++)
        {
            RectTransform rect = new GameObject("Sparkle", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(area, false);
            float size = Random.Range(SparkleMinSize, SparkleMaxSize);
            rect.sizeDelta = new Vector2(size, size);

            Image img = rect.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;

            sparkles[i] = new Sparkle
            {
                rect = rect,
                image = img,
                position = new Vector2(Random.value, Random.value),
                rise = Random.Range(0.015f, 0.045f),
                sway = Random.Range(0.005f, 0.02f),
                twinkleSpeed = Random.Range(1.5f, 4f),
                phase = Random.Range(0f, Mathf.PI * 2f),
            };
        }
    }

    // 가운데가 밝고 십자 모양으로 빛이 뻗는 반짝이 그림을 코드로 만듦
    private static Sprite CreateSparkleSprite()
    {
        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float c = (size - 1) / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x - c) / c;
                float dy = Mathf.Abs(y - c) / c;
                float glow = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                float cross = Mathf.Clamp01(1f - dx * 6f) * (1f - dy) + Mathf.Clamp01(1f - dy * 6f) * (1f - dx);
                float a = Mathf.Clamp01(glow * glow + cross * 0.8f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    private void Update()
    {
        time += Time.deltaTime;

        // 1. 천천히 줌인
        float zoom = Mathf.Min(MaxZoom, 1f + ZoomPerSecond * time);
        imageRect.localScale = new Vector3(zoom, zoom, 1f);

        // 2. 무대 조명처럼 밝기가 은은하게 흔들림 (박자가 겹치지 않게 사인 세 개를 섞음)
        float wave = Mathf.Sin(time * 1.3f) * 0.6f + Mathf.Sin(time * 3.7f + 1f) * 0.3f + Mathf.Sin(time * 7.1f + 2f) * 0.1f;
        float brightness = 1f - FlickerDepth * (0.5f + 0.5f * wave);
        image.color = new Color(brightness, brightness, brightness, 1f);

        // 3. 금색 반짝이가 천천히 떠오르며 반짝임. 화면 위로 나가면 아래에서 다시 나옴
        for (int i = 0; i < sparkles.Length; i++)
        {
            ref Sparkle s = ref sparkles[i];
            s.position.y += s.rise * Time.deltaTime;
            if (s.position.y > 1.05f)
            {
                s.position.y = -0.05f;
                s.position.x = Random.value;
            }
            float x = s.position.x + Mathf.Sin(time * 0.8f + s.phase) * s.sway;
            s.rect.anchorMin = s.rect.anchorMax = new Vector2(x, s.position.y);
            s.rect.anchoredPosition = Vector2.zero;

            float twinkle = 0.5f + 0.5f * Mathf.Sin(time * s.twinkleSpeed + s.phase);
            Color color = SparkleColor;
            color.a = twinkle * twinkle;
            s.image.color = color;
        }
    }
}
