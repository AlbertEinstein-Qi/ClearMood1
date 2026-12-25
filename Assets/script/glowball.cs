using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class glowball : MonoBehaviour
{
    [Header("浮动设置")]
    public float floatAmplitude = 0.1f;
    public float floatSpeed = 1.2f;

    private Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        float offsetY = Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
        transform.position = startPos + new Vector3(0f, offsetY, 0f);
    }
}
