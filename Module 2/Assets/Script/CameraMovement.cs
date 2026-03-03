using UnityEngine;

public class CameraMovement : MonoBehaviour
{
    [SerializeField] Transform target;

    [Header("Smoothing")]
    [Tooltip("Approximate time for the camera to reach the target position (seconds)")]
    [SerializeField] float smoothTime = 0.12f;

    Vector3 offset;
    Vector3 velocity = Vector3.zero;

    void Start()
    {
        if (target != null)
            offset = transform.position - target.position;
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 targetPos = target.position + offset;
        targetPos.z = transform.position.z;
        transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref velocity, smoothTime);
    }
}
