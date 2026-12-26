using UnityEngine;

public class CameraCrap : MonoBehaviour
{
    Transform target;

    float distance = 16f;
    float height = 1.5f;

    float mouseSensitivity = 7f;

    float minVerticalAngle = -20f;
    float maxVerticalAngle = 80f;

    float positionSmoothTime = 0.01f;

    float yaw;
    float pitch = 15f;

    Vector3 currentVelocity;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        target = GameObject.FindGameObjectWithTag("Player").transform;

        yaw = transform.eulerAngles.y;
    }

    void LateUpdate()
    {
        if (target == null) return;

        yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
        pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;

        // no upside down!
        pitch = Mathf.Clamp(pitch, minVerticalAngle, maxVerticalAngle);

        // orbit
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);

        Vector3 focusPoint = target.position + Vector3.up * height;

        Vector3 desiredPosition = focusPoint - rotation * Vector3.forward * distance;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref currentVelocity,
            positionSmoothTime
        );

        transform.LookAt(focusPoint);
    }
}
