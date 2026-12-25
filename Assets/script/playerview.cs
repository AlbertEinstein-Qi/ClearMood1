using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class playerview : MonoBehaviour
{
    public float mouseSensitivity = 2f;
    public float minPitchAngle = -80f;
    public float maxPitchAngle = 80f;

    private float yaw = 0f;
    private float pitch = 0f;

    private Transform camTransform;

    void Start()
    {
        if (Camera.main != null)
            camTransform = Camera.main.transform;
        else
            camTransform = transform;

        yaw = transform.eulerAngles.y;
        Vector3 camEuler = camTransform.eulerAngles;
        pitch = camEuler.x > 180f ? camEuler.x - 360f : camEuler.x;
    }

    void Update()
    {
        if (!Input.GetMouseButton(2)) return;

        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        yaw += mouseX * mouseSensitivity;
        pitch -= mouseY * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, minPitchAngle, maxPitchAngle);

        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        camTransform.localEulerAngles = new Vector3(pitch, 0f, 0f);
    }
}
