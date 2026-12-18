using UnityEngine;
#if !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

// Player 오브젝트에 붙이세요. Collider2D(Circle 추천)는 직접 추가해야 합니다.
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 3f; // 기획서 기준 3 units/s

    private Rigidbody2D rb;
    private Vector2 input;

    private void Awake()
    {

        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;      // 탑다운이라 중력 없음
        rb.freezeRotation = true;  // 벽에 부딪혀도 회전하지 않게
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // 마찰 0: 벽에 비스듬히 부딪혀도 걸리지 않고 미끄러지게
        rb.sharedMaterial = new PhysicsMaterial2D("PlayerNoFriction")
        {
            friction = 0f,
            bounciness = 0f
        };
    }

   private void Update()
    {
        // 대각선 이동이 더 빨라지지 않도록 정규화
        input = ReadInput().normalized;
    }

    private void FixedUpdate()
    {
        SetVelocity(input * moveSpeed);
    }

    private void OnDisable()
    {
        // 게임오버 등으로 이 스크립트를 끄면 바로 멈춤
        input = Vector2.zero;
        if (rb != null) SetVelocity(Vector2.zero);
    }

    private void SetVelocity(Vector2 velocity)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = velocity;
#else
        rb.velocity = velocity;
#endif
    }

    private static Vector2 ReadInput()
    {
        Vector2 dir = Vector2.zero;
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKey(KeyCode.W)) dir.y += 1f;
        if (Input.GetKey(KeyCode.S)) dir.y -= 1f;
        if (Input.GetKey(KeyCode.D)) dir.x += 1f;
        if (Input.GetKey(KeyCode.A)) dir.x -= 1f;
#else
        Keyboard kb = Keyboard.current;
        if (kb == null) return dir;
        if (kb.wKey.isPressed) dir.y += 1f;
        if (kb.sKey.isPressed) dir.y -= 1f;
        if (kb.dKey.isPressed) dir.x += 1f;
        if (kb.aKey.isPressed) dir.x -= 1f;
#endif
        return dir;
    }
}
