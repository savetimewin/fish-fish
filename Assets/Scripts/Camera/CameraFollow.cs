using UnityEngine;
using System.Collections;

public class CameraFollow : MonoBehaviour
{
    public Transform player;
    public float smoothSpeed = 5f;
    public float maxOffset = 3f;

    void Awake()
    {
        RefreshRate refreshRate = Screen.currentResolution.refreshRateRatio;

        Time.fixedDeltaTime = (float)(1f / refreshRate.value);
        Application.targetFrameRate = (int)refreshRate.value;
        QualitySettings.vSyncCount = 1;
    }

    private bool snapToTarget = false;

    public void MoveRooms()
    {
        snapToTarget = true;
    }

    void LateUpdate()
    {
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0f;

        Vector3 desiredPos = (player.position + mousePos) / 2f;

        Vector3 offset = desiredPos - player.position;
        if (offset.magnitude > maxOffset)
            offset = offset.normalized * maxOffset;

        Vector3 targetPos = player.position + offset;

        targetPos.z = transform.position.z;

        if (snapToTarget)
        {
            transform.position = targetPos;
            snapToTarget = false;
        }
        else
        {
            transform.position = Vector3.Lerp(transform.position, targetPos, smoothSpeed * Time.deltaTime);
        }
    }
}