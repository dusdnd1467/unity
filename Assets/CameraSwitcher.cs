
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraSwitcher : MonoBehaviour
{
    public Camera firstPersonCamera;
    public Camera topViewCamera;

    private bool isTopView = false;

    void Start()
    {
        ApplyCamera();
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        // Tab 키를 누르면 시점 전환
        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            isTopView = !isTopView;
            ApplyCamera();
        }
    }

    void ApplyCamera()
    {
        firstPersonCamera.enabled = !isTopView;
        topViewCamera.enabled = isTopView;
    }
}
