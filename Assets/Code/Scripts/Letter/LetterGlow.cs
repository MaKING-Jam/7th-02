using UnityEngine;
using UnityEngine.Rendering.Universal;

/// 편지의 은은한 금색 반짝임. Point Light 2D 오브젝트에 붙인다.
[RequireComponent(typeof(Light2D))]
public class LetterGlow : MonoBehaviour
{
    [SerializeField] Color color = new Color(1f, 0.82f, 0.35f);
    [SerializeField] float minIntensity = 0.25f;
    [SerializeField] float maxIntensity = 0.7f;
    [SerializeField] float speed = 2f;

    Light2D glow;
    float offset;

    void Awake()
    {
        glow = GetComponent<Light2D>();
        glow.color = color;
        offset = Random.Range(0f, Mathf.PI * 2f); // 편지마다 박자를 다르게
    }

    void Update()
    {
        float t = (Mathf.Sin(Time.time * speed + offset) + 1f) * 0.5f;
        glow.intensity = Mathf.Lerp(minIntensity, maxIntensity, t);
    }
}
