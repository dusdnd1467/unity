
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class TrainingCameraManager : MonoBehaviour
{
    [System.Serializable]
    public class MapData
    {
        public Transform mapCenter;
        public Transform firstPersonPoint;
    }

    [Header("Cameras")]
    public Camera overviewCamera;
    public Camera mapTopCamera;
    public Camera firstPersonCamera;
    public Camera miniMapCamera;

    [Header("Training Maps")]
    public MapData[] maps = new MapData[16];

    [Header("MiniMap UI")]
    public RawImage miniMapDisplay;
    public RenderTexture miniMapTexture;

    [Header("Camera Settings")]
    public float topViewHeight = 30f;
    public float topViewSize = 20f;

    public float miniMapHeight = 30f;
    public float miniMapSize = 20f;

    [Header("Current State")]
    [SerializeField] private int selectedMap = 0;
    [SerializeField] private int viewMode = 0;
    [SerializeField] private bool showMiniMap = true;

    void Start()
    {
        // 연결 상태 확인
        if (overviewCamera == null ||
            mapTopCamera == null ||
            firstPersonCamera == null ||
            miniMapCamera == null ||
            miniMapDisplay == null ||
            miniMapTexture == null ||
            maps == null ||
            maps.Length == 0)
        {
            Debug.LogError("CameraManager 연결 상태를 확인하세요.");
            enabled = false;
            return;
        }

        for (int i = 0; i < maps.Length; i++)
        {
            if (maps[i] == null ||
                maps[i].mapCenter == null ||
                maps[i].firstPersonPoint == null)
            {
                Debug.LogError(
                    "Map " + (i + 1) + " 설정을 확인하세요."
                );

                enabled = false;
                return;
            }
        }

        selectedMap = 0;
        viewMode = 0;

        // 메인 화면용 카메라 설정
        overviewCamera.targetTexture = null;
        mapTopCamera.targetTexture = null;
        firstPersonCamera.targetTexture = null;

        overviewCamera.orthographic = true;
        mapTopCamera.orthographic = true;
        firstPersonCamera.orthographic = false;
        miniMapCamera.orthographic = true;

        // 미니맵 텍스처 연결
        miniMapCamera.targetTexture = miniMapTexture;
        miniMapDisplay.texture = miniMapTexture;

        UpdateCameraPositions();
        ApplyCameraMode();
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null) return;

        // 1: 전체 맵
        if (keyboard.digit1Key.wasPressedThisFrame)
        {
            viewMode = 0;
            ApplyCameraMode();
        }

        // 2: 개별 맵 탑뷰
        if (keyboard.digit2Key.wasPressedThisFrame)
        {
            viewMode = 1;
            ApplyCameraMode();
        }

        // 3: 개별 맵 1인칭
        if (keyboard.digit3Key.wasPressedThisFrame)
        {
            viewMode = 2;
            ApplyCameraMode();
        }

        // Tab: 시점 순환
        if (keyboard.tabKey.wasPressedThisFrame)
        {
            viewMode = (viewMode + 1) % 3;
            ApplyCameraMode();
        }

        // > 키: 다음 맵
        if (keyboard.periodKey.wasPressedThisFrame)
        {
            selectedMap =
                (selectedMap + 1) % maps.Length;

            Debug.Log("Selected Map: " + (selectedMap + 1));
        }

        // < 키: 이전 맵
        if (keyboard.commaKey.wasPressedThisFrame)
        {
            selectedMap =
                (selectedMap - 1 + maps.Length)
                % maps.Length;

            Debug.Log("Selected Map: " + (selectedMap + 1));
        }
        // M: 미니맵 표시 / 숨기기
        if (keyboard.mKey.wasPressedThisFrame)
        {
            showMiniMap = !showMiniMap;
            ApplyCameraMode();
        }
    }

    void LateUpdate()
    {
        UpdateCameraPositions();
    }

    void UpdateCameraPositions()
    {
        MapData currentMap = maps[selectedMap];

        if (currentMap == null) return;

        // 선택한 맵의 중심점
        Vector3 center = currentMap.mapCenter.position;

        Quaternion topRotation =
            Quaternion.Euler(90f, 0f, 0f);

        // 개별 맵 탑뷰
        mapTopCamera.transform.SetPositionAndRotation(
            center + Vector3.up * topViewHeight,
            topRotation
        );

        mapTopCamera.orthographicSize = topViewSize;

        // 미니맵
        miniMapCamera.transform.SetPositionAndRotation(
            center + Vector3.up * miniMapHeight,
            topRotation
        );

        miniMapCamera.orthographicSize = miniMapSize;

        // 1인칭 카메라
        firstPersonCamera.transform.SetPositionAndRotation(
            currentMap.firstPersonPoint.position,
            currentMap.firstPersonPoint.rotation
        );
    }

    void ApplyCameraMode()
    {
        // 메인 화면용 카메라는 하나만 활성화
        overviewCamera.enabled = viewMode == 0;
        mapTopCamera.enabled = viewMode == 1;
        firstPersonCamera.enabled = viewMode == 2;

        // 미니맵은 독립적으로 제어
        miniMapCamera.enabled = showMiniMap;
        miniMapDisplay.gameObject.SetActive(showMiniMap);
    }
}
