using UnityEngine;

// Main Camera에 붙이고, Target 칸에 Player를 드래그하세요.
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.15f; // 작을수록 바짝 따라감

    private Vector3 velocity;

    private void Start()
    {
        // 시작할 때는 미끄러지지 않고 바로 Player를 비춤
        if (target != null)
            transform.position = new Vector3(target.position.x, target.position.y, transform.position.z);
    }

    private void LateUpdate()
    {
        if (target == null) return;

        // 카메라의 z(-10)는 유지해야 화면이 보임
        Vector3 goal = new Vector3(target.position.x, target.position.y, transform.position.z);
        transform.position = Vector3.SmoothDamp(transform.position, goal, ref velocity, smoothTime);
    }
}
