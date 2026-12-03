using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 에이전트(적 또는 플레이어)가 잡고 운반(Grab), 고정(Lock), 채널링 잠금 해제(Unlock)할 수 있는 상자 컴포넌트입니다.
/// 상자는 물리 시뮬레이션 영향 없이 움직이는 Kinematic Rigidbody이며, 운반 중에는 운반자를 따라 이동합니다.
/// </summary>
[SelectionBase]
[RequireComponent(typeof(BoxCollider))]
[RequireComponent(typeof(Rigidbody))]
public class MovableBox : MonoBehaviour
{
    /// <summary>잠금 해제 채널링 진행 중 주기적으로 소리를 발생시키는 간격 (초)</summary>
    private const float UnlockSoundInterval = 0.5f;

    /// <summary>열린(미잠금) 상자의 태그</summary>
    private const string UnlockedBoxTag = "Box";

    /// <summary>고정(잠금) 상태 상자의 태그 (RayPerceptionSensor가 시야로 식별)</summary>
    private const string LockedBoxTag = "LockedBox";

    /// <summary>채널링 중 시각 효과(MaterialPropertyBlock)를 갱신할 진행도 변화 임계치</summary>
    private const float VisualProgressThreshold = 0.05f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [Header("상호작용 설정")]
    [Tooltip("고정된 상자를 해제하는 데 걸리는 시간 (초)")]
    public float unlockDuration = 3.0f;

    [Tooltip("상자 표면으로부터 상호작용 가능한 최대 거리 (2.5m)")]
    public float interactionDistance = 2.5f;

    [Tooltip("에피소드 시작 시 기본 고정 여부")]
    public bool startLocked = true;

    [Tooltip("운반 중 에이전트 중심에서 상자 표면까지의 앞쪽 여유 거리 (m)")]
    public float carryClearance = 0.8f;

    [Header("쿨타임 설정")]
    [Tooltip("상자가 잠긴 직후 잠금 해제를 시도할 수 있을 때까지의 쿨타임 (초)")]
    public float unlockCooldown = 1.0f;

    [Header("시각 피드백 색상")]
    [Tooltip("미잠금 일반 상태 색상")]
    public Color unlockedColor = new Color(0.75f, 0.58f, 0.36f, 1f);

    [Tooltip("운반(Grab) 중일 때 색상")]
    public Color grabbedColor = new Color(0.35f, 0.85f, 0.95f, 1f);

    [Tooltip("고정(Lock) 상태 색상")]
    public Color lockedColor = new Color(0.9f, 0.25f, 0.2f, 1f);

    [Tooltip("잠금 해제 채널링 진행 중 색상")]
    public Color unlockingColor = new Color(1.0f, 0.85f, 0.2f, 1f);

    [Header("실시간 상태 (인스펙터 모니터링용)")]
    [SerializeField] private bool isLocked;
    [SerializeField] private float unlockProgress;
    [SerializeField] private GameObject currentCarrier;
    [SerializeField] private GameObject currentUnlocker;
    [SerializeField] private SoundSource lockedBy = SoundSource.None;
    private SoundSource unlockerSource = SoundSource.None;

    /// <summary>현재 상자가 고정(잠금) 상태인지 여부</summary>
    public bool IsLocked => isLocked;

    /// <summary>잠금 해제 진행도 정규화 비율 (0.0 ~ 1.0)</summary>
    public float UnlockNormalized => unlockDuration > 0f ? Mathf.Clamp01(unlockProgress / unlockDuration) : 0f;

    /// <summary>현재 상자를 잡고 운반 중인 게임 오브젝트</summary>
    public GameObject CurrentCarrier => currentCarrier;

    /// <summary>현재 상자를 잠금 해제 채널링 중인 게임 오브젝트</summary>
    public GameObject CurrentUnlocker => currentUnlocker;

    /// <summary>상자를 잠근 주체 (SoundSource.Player 또는 SoundSource.Enemy)</summary>
    public SoundSource LockedBy => lockedBy;

    private MazeArea area;
    private Rigidbody rb;
    private BoxCollider boxCollider;
    private Renderer[] visualRenderers;
    private MaterialPropertyBlock propBlock;

    private InitialPose initialPose;

    private MazeAgentBase currentCarrierAgent;
    private float unlockSoundTimer;
    private float unlockAvailableTime;
    private float lastVisualUnlockNormalized = -1f;
    private bool editorVisualApplied;

    /// <summary>
    /// 컴포넌트 초기화 및 물리/콜라이더 설정을 구성합니다.
    /// </summary>
    private void Awake()
    {
        EnsureComponents();
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            editorVisualApplied = false;
            UpdateVisualState();
            editorVisualApplied = true;
        }
    }

    /// <summary>
    /// 소속 MazeArea 참조를 주입받아 초기화합니다.
    /// </summary>
    /// <param name="mazeArea">상자가 속한 MazeArea 인스턴스</param>
    public void Initialize(MazeArea mazeArea)
    {
        area = mazeArea;
        EnsureComponents();
    }

    /// <summary>
    /// 필수 물리 컴포넌트(BoxCollider, Rigidbody)를 확인하고 키네마틱 설정 및 초기 좌표를 캐싱합니다.
    /// </summary>
    private void EnsureComponents()
    {
        if (boxCollider == null)
        {
            boxCollider = GetComponent<BoxCollider>();
            boxCollider.isTrigger = false;
            boxCollider.enabled = true;
        }

        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        if (area == null) area = GetComponentInParent<MazeArea>();

        // 초기 위치는 런타임 시작 시 1회만 확정 기록
        initialPose.CaptureOnce(transform);

        CacheRenderers();
        UpdateBoxTag();
        UpdateVisualState();
    }

    /// <summary>
    /// 상자의 잠금 상태에 따라 태그를 Box 또는 LockedBox로 갱신하여,
    /// 레이캐스트 센서(RayPerceptionSensor)가 시각적으로 상태를 식별할 수 있도록 합니다.
    /// </summary>
    private void UpdateBoxTag()
    {
        gameObject.tag = isLocked ? LockedBoxTag : UnlockedBoxTag;
    }

    /// <summary>
    /// 시각적 피드백 표현을 위해 메시가 존재하는 자식 렌더러 컴포넌트를 캐싱합니다.
    /// </summary>
    private void CacheRenderers()
    {
        Renderer[] all = GetComponentsInChildren<Renderer>(true);
        List<Renderer> valid = new List<Renderer>();
        for (int i = 0; i < all.Length; i++)
        {
            Renderer r = all[i];
            if (r == null) continue;
            MeshFilter mf = r.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh == null) continue;
            valid.Add(r);
        }
        visualRenderers = valid.ToArray();
    }

    /// <summary>
    /// 물리 틱마다 운반 이동 추적 및 잠금 해제 자동 채널링을 수행합니다.
    /// </summary>
    private void FixedUpdate()
    {
        // 1. 운반(Grab) 이동 처리 — 마지막 이동 방향 앞쪽으로 즉시 배치
        if (currentCarrier != null)
        {
            if (isLocked || !currentCarrier.activeInHierarchy)
            {
                StopGrab();
            }
            else
            {
                Vector3 targetPos = ComputeCarryPosition(currentCarrier, currentCarrierAgent);
                rb.MovePosition(targetPos);
            }
        }

        // 2. 잠금 해제 자동 채널링 진행 (1회 입력 시 자동 채널링 유지)
        if (isLocked && currentUnlocker != null)
        {
            if (!currentUnlocker.activeInHierarchy || !IsInRange(currentUnlocker.transform.position))
            {
                CancelChannelUnlock();
            }
            else
            {
                unlockProgress += Time.fixedDeltaTime;
                unlockSoundTimer -= Time.fixedDeltaTime;
                if (unlockSoundTimer <= 0f)
                {
                    if (area != null) area.EmitSound(transform.position, unlockerSource, "BoxUnlockChanneling");
                    unlockSoundTimer = UnlockSoundInterval;
                }

                if (unlockProgress >= unlockDuration)
                {
                    CompleteUnlock();
                }
                else
                {
                    UpdateVisualStateIfChanged();
                }
            }
        }
    }

    /// <summary>
    /// 운반자가 마지막으로 이동한 방향 앞쪽의 상자 배치 좌표를 계산합니다.
    /// </summary>
    private Vector3 ComputeCarryPosition(GameObject carrier, MazeAgentBase carrierAgent)
    {
        Vector3 dir = (carrierAgent != null && carrierAgent.LastMoveDirection.sqrMagnitude > 0.0001f)
            ? carrierAgent.LastMoveDirection
            : Vector3.forward;
        dir.y = 0f;
        if (dir.sqrMagnitude <= 0.0001f) dir = Vector3.forward;
        dir.Normalize();

        Vector3 lossy = transform.lossyScale;
        Vector3 absScale = new Vector3(Mathf.Abs(lossy.x), Mathf.Abs(lossy.y), Mathf.Abs(lossy.z));
        Vector3 half = boxCollider != null
            ? Vector3.Scale(boxCollider.size * 0.5f, absScale)
            : absScale * 0.5f;
        float boxRadiusAlongDir = Mathf.Abs(dir.x) * half.x + Mathf.Abs(dir.z) * half.z;

        Vector3 target = carrier.transform.position + dir * (boxRadiusAlongDir + Mathf.Max(0.1f, carryClearance));
        if (boxCollider != null && boxCollider.center.sqrMagnitude > 0.0001f)
        {
            Vector3 centerOffset = transform.TransformVector(new Vector3(boxCollider.center.x, 0f, boxCollider.center.z));
            target -= centerOffset;
        }
        target.y = initialPose.Position.y;
        return target;
    }

    /// <summary>
    /// 에피소드 리셋 시 상자의 위치, 잠금 상태, 채널링, 쿨타임 및 충돌 무시 관계를 초기 상태로 복구합니다.
    /// </summary>
    public void ResetBox()
    {
        EnsureComponents();
        StopGrab(null, autoLock: false);
        CancelChannelUnlock();

        // 에피소드 리셋 시 남아있을 수 있는 에이전트 간의 충돌 무시 상태 완벽 해제
        if (area != null)
        {
            if (area.player != null) SetIgnoreCollision(area.player.gameObject, false);
            if (area.enemy != null) SetIgnoreCollision(area.enemy.gameObject, false);
        }

        isLocked = startLocked;
        lockedBy = SoundSource.None;
        unlockerSource = SoundSource.None;
        unlockProgress = 0f;
        unlockAvailableTime = 0f;

        initialPose.Restore(transform, rb);

        UpdateBoxTag();
        UpdateVisualState();
    }

    /// <summary>
    /// 주어진 좌표로부터 상자 콜라이더 표면까지의 2D 평면 거리를 계산합니다.
    /// </summary>
    /// <param name="actorPosition">에이전트 월드 좌표</param>
    /// <returns>상자 표면까지의 최단 평면 거리</returns>
    public float GetSurfaceDistance(Vector3 actorPosition)
    {
        Vector3 flatActor = new Vector3(actorPosition.x, transform.position.y, actorPosition.z);
        Vector3 closest = boxCollider.ClosestPoint(flatActor);
        closest.y = transform.position.y;
        return Vector3.Distance(flatActor, closest);
    }

    /// <summary>
    /// 에이전트와 상자 사이에 벽(Wall 레이어) 장애물이 가로막고 있는지 검사합니다.
    /// </summary>
    /// <param name="actorPosition">에이전트 위치</param>
    /// <returns>벽으로 가려지지 않았으면 true</returns>
    public bool HasLineOfSight(Vector3 actorPosition)
    {
        Vector3 origin = actorPosition + Vector3.up * 0.5f;
        Vector3 targetPoint = boxCollider.ClosestPoint(origin);
        targetPoint.y = origin.y;

        Vector3 rayDir = targetPoint - origin;
        float dist = rayDir.magnitude;
        if (dist <= 0.15f) return true;

        // 상자가 벽에 밀착된 경우를 고려해 표면 직전(dist - 0.05f)까지만 Wall 레이어 Linecast 검사
        Vector3 endPoint = origin + (rayDir / dist) * Mathf.Max(0.01f, dist - 0.05f);
        return !Physics.Linecast(origin, endPoint, MazeArea.WallLayerMask, QueryTriggerInteraction.Ignore);
    }

    /// <summary>
    /// 주어진 시야 레이가 이 상자 콜라이더에 의해 가로막히는지 검사합니다.
    /// </summary>
    public bool BlocksLineOfSight(Ray ray, float distance)
    {
        return gameObject.activeInHierarchy
            && boxCollider != null
            && boxCollider.enabled
            && boxCollider.Raycast(ray, out _, distance);
    }

    /// <summary>
    /// 에이전트가 상호작용 사거리(2.5m) 이내에 있고 벽에 가려지지 않았는지 검사합니다.
    /// </summary>
    /// <param name="actorPosition">에이전트 위치</param>
    /// <returns>상호작용 가능 범위 내이면 true</returns>
    public bool IsInRange(Vector3 actorPosition)
    {
        return GetSurfaceDistance(actorPosition) <= interactionDistance && HasLineOfSight(actorPosition);
    }

    /// <summary>
    /// 에이전트가 상자를 잡고 운반을 시작하도록 시도합니다.
    /// </summary>
    /// <param name="actor">상자를 잡으려는 에이전트</param>
    /// <returns>잡기 성공 시 true</returns>
    public bool TryGrab(GameObject actor)
    {
        if (actor == null || isLocked || (currentCarrier != null && currentCarrier != actor)) return false;
        if (!IsInRange(actor.transform.position)) return false;
        if (currentCarrier == actor) return true;

        currentCarrier = actor;
        currentCarrierAgent = actor.GetComponent<MazeAgentBase>();

        Vector3 targetPos = ComputeCarryPosition(currentCarrier, currentCarrierAgent);
        rb.position = targetPos;
        transform.position = targetPos;

        SetIgnoreCollision(actor, true);
        UpdateVisualState();

        EmitSoundIfPossible(GetActorSoundSource(actor), "BoxGrab");

        return true;
    }

    /// <summary>
    /// 운반 중인 상자를 내려놓습니다. autoLock이 true이면 내려놓는 즉시 상자를 고정(Lock)합니다.
    /// </summary>
    /// <param name="actor">운반을 해제하는 주체 (null이면 강제 해제)</param>
    /// <param name="autoLock">내려놓은 뒤 자동으로 고정할지 여부</param>
    public void StopGrab(GameObject actor = null, bool autoLock = true)
    {
        if (currentCarrier == null)
        {
            if (actor != null) SetIgnoreCollision(actor, false);
            return;
        }

        if (actor != null && currentCarrier != actor)
        {
            SetIgnoreCollision(actor, false);
            return;
        }

        GameObject carrier = currentCarrier;
        currentCarrier = null;
        currentCarrierAgent = null;
        SetIgnoreCollision(carrier, false);
        UpdateVisualState();

        if (autoLock && !isLocked)
        {
            LockBox(GetActorSoundSource(carrier));
        }
    }

    private void LockBox(SoundSource source)
    {
        if (isLocked) return;

        CancelChannelUnlock();
        isLocked = true;
        lockedBy = source;
        unlockAvailableTime = Time.fixedTime + unlockCooldown;

        EmitSoundIfPossible(source, "BoxLock");
        UpdateBoxTag();
        UpdateVisualState();
    }

    /// <summary>
    /// 1회 입력 시 호출되어 잠금 해제 채널링을 자동으로 시작합니다.
    /// </summary>
    /// <param name="actor">해제를 시도하는 에이전트</param>
    /// <param name="source">해제자의 소리 주체</param>
    /// <returns>채널링 시작 성공 시 true</returns>
    public bool StartChannelUnlock(GameObject actor, SoundSource source)
    {
        if (actor == null || !isLocked) return false;
        if (Time.fixedTime < unlockAvailableTime) return false;
        if (!IsInRange(actor.transform.position)) return false;
        if (currentUnlocker != null && currentUnlocker != actor) return false;

        if (currentUnlocker == actor) return true; // 이미 채널링 중

        currentUnlocker = actor;
        unlockerSource = source;
        unlockProgress = 0f;
        unlockSoundTimer = 0f;

        EmitSoundIfPossible(source, "BoxUnlockStart");
        UpdateVisualState();
        return true;
    }

    /// <summary>
    /// 채널링 완료 시 상자 잠금을 해제하고 완료 소리 전파 및 에이전트 알림을 수행합니다.
    /// </summary>
    private void CompleteUnlock()
    {
        SoundSource finishedSource = unlockerSource;

        isLocked = false;
        lockedBy = SoundSource.None;
        unlockerSource = SoundSource.None;
        unlockProgress = 0f;
        currentUnlocker = null;

        EmitSoundIfPossible(finishedSource, "BoxUnlockComplete");

        UpdateBoxTag();
        UpdateVisualState();
    }

    /// <summary>
    /// 진행 중이던 잠금 해제 채널링을 취소하고 진행 시간을 0으로 리셋합니다.
    /// </summary>
    /// <param name="actor">취소를 요청한 주체 (null이면 강제 취소)</param>
    public void CancelChannelUnlock(GameObject actor = null)
    {
        if (actor != null && currentUnlocker != actor) return;
        if (currentUnlocker == null && unlockProgress <= 0f) return;

        currentUnlocker = null;
        unlockerSource = SoundSource.None;
        unlockProgress = 0f;
        UpdateVisualState();
    }

    /// <summary>
    /// 상자와 에이전트 간의 물리 콜라이더 충돌 무시 설정을 켜거나 끕니다. (운반 중 겹침 방지 및 튕김 억제)
    /// </summary>
    /// <param name="actor">대상 에이전트 게임 오브젝트</param>
    /// <param name="ignore">충돌 무시 여부</param>
    private void SetIgnoreCollision(GameObject actor, bool ignore)
    {
        if (actor == null || boxCollider == null || !boxCollider.enabled || !gameObject.activeInHierarchy) return;

        Collider[] actorColliders = actor.TryGetComponent<MazeAgentBase>(out var agent) && agent.Colliders != null
            ? agent.Colliders
            : actor.GetComponentsInChildren<Collider>(true);

        for (int i = 0; i < actorColliders.Length; i++)
        {
            Collider actorCollider = actorColliders[i];
            if (actorCollider != null && actorCollider.enabled && actorCollider.gameObject.activeInHierarchy)
            {
                Physics.IgnoreCollision(actorCollider, boxCollider, ignore);
            }
        }
    }

    /// <summary>
    /// 에이전트 오브젝트에서 소리 주체(SoundSource)를 안전하게 조회합니다.
    /// </summary>
    private static SoundSource GetActorSoundSource(GameObject actor)
    {
        return actor != null && actor.TryGetComponent<MazeAgentBase>(out var agent)
            ? agent.SoundSource
            : SoundSource.None;
    }

    /// <summary>
    /// 소속 MazeArea가 할당되어 있을 때만 사운드 이벤트를 전파합니다.
    /// </summary>
    private void EmitSoundIfPossible(SoundSource source, string reason)
    {
        if (area != null)
        {
            area.EmitSound(transform.position, source, reason);
        }
    }

    /// <summary>
    /// 현재 상자의 잠금/운반/채널링 상태에 부합하는 베이스 색상을 계산합니다.
    /// </summary>
    /// <returns>적용할 기본 색상</returns>
    private Color GetCurrentColor()
    {
        bool lockedVisual = Application.isPlaying ? isLocked : startLocked;
        if (lockedVisual)
        {
            return (Application.isPlaying && currentUnlocker != null && unlockProgress > 0f)
                ? Color.Lerp(lockedColor, unlockingColor, UnlockNormalized)
                : lockedColor;
        }

        return (Application.isPlaying && currentCarrier != null) ? grabbedColor : unlockedColor;
    }

    /// <summary>
    /// 채널링 진행 중 색상 변화량이 임계치 이상일 때만 MaterialPropertyBlock을 갱신합니다.
    /// </summary>
    private void UpdateVisualStateIfChanged()
    {
        float currentNormalized = UnlockNormalized;
        if (lastVisualUnlockNormalized < 0f || Mathf.Abs(currentNormalized - lastVisualUnlockNormalized) >= VisualProgressThreshold)
        {
            UpdateVisualState();
        }
    }

    /// <summary>
    /// MaterialPropertyBlock을 통해 렌더러의 색상 및 발광을 상태에 맞게 실시간 갱신합니다.
    /// </summary>
    private void UpdateVisualState()
    {
        lastVisualUnlockNormalized = (isLocked && currentUnlocker != null) ? UnlockNormalized : -1f;

        if (visualRenderers == null || visualRenderers.Length == 0)
        {
            CacheRenderers();
            if (visualRenderers == null || visualRenderers.Length == 0) return;
        }

        if (propBlock == null) propBlock = new MaterialPropertyBlock();

        bool lockedVisual = Application.isPlaying ? isLocked : startLocked;
        Color targetColor = GetCurrentColor();
        Color emissionColor = Application.isPlaying && (lockedVisual || currentCarrier != null)
            ? targetColor * 0.45f
            : Color.black;

        for (int i = 0; i < visualRenderers.Length; i++)
        {
            Renderer r = visualRenderers[i];
            r.GetPropertyBlock(propBlock);
            propBlock.SetColor(BaseColorId, targetColor);
            propBlock.SetColor(ColorId, targetColor);
            propBlock.SetColor(EmissionColorId, emissionColor);
            r.SetPropertyBlock(propBlock);
        }
    }

    /// <summary>
    /// 씬 뷰에서 상자의 잠금/운반 상태를 가시화하기 위한 기즈모를 렌더링합니다.
    /// </summary>
    private void OnDrawGizmos()
    {
        if (!Application.isPlaying && !editorVisualApplied)
        {
            UpdateVisualState();
            editorVisualApplied = true;
        }

        if (isLocked)
        {
            Gizmos.color = currentUnlocker != null ? unlockingColor : lockedColor;
            Gizmos.DrawWireCube(transform.position, transform.localScale * 1.05f);
        }
        else if (currentCarrier != null)
        {
            Gizmos.color = grabbedColor;
            Gizmos.DrawWireCube(transform.position, transform.localScale * 1.05f);
        }
    }
}
