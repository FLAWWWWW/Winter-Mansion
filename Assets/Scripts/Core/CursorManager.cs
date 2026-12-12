using System;
using UnityEngine;

[DefaultExecutionOrder(10000)]
public class CursorManager : MonoBehaviour
{
    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        ApplyCursorSettings();
    }

    private void OnEnable()
    {
        ApplyCursorSettings();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            ApplyCursorSettings();
        }
    }

    private void LateUpdate()
    {
        ApplyCursorSettings();
    }

    private void ApplyCursorSettings()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
