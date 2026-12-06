using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Policies;
using Unity.MLAgents.Sensors;

/// <summary>
/// 미로 술래잡기 환경의 공통 에이전트 기반 클래스 (PlayerAgent 및 EnemyAgent의 부모 클래스).
/// 물리 속도 기반 이동, 상자(MovableBox) 조작 상호작용, 수동 조작(Heuristic),
/// 소리 및 주변 환경 관측 수집, 시작 자세 기록 및 리셋 파이프라인을 캡슐화합니다.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public abstract class MazeAgentBase : Agent
{
    /// <summary>위치 관측값 정규화 계수 (월드 좌표 거리를 신경망 입력 범위인 약 [-1, 1]로 스케일링)</summary>
    protected const float ObservationPositionScale = 0.05f;

    /// <summary>미니맵 관측에 포함할 고정 탈출문 슬롯 수</summary>
    private const int MinimapDoorSlots = 2;

    /// <summary>이산 액션 브랜치 0: 8방향 이동 + 정지 (0~8, 크기 9)</summary>
    private const int MoveActionBranch = 0;

    /// <summary>이산 액션 브랜치 1: 상자 상호작용 (0~1, 크기 2)</summary>
    private const int BoxActionBranch = 1;

    private const float DiagonalScale = 0.70710678f;

    /// <summary>이산 이동 액션(0~8)에 대응하는 수평 단위 방향 벡터 (0=정지, 1~8=북부터 시계 방향 8방향)</summary>
    private static readonly Vector3[] MoveDirections =
    {
        Vector3.zero,                                    // 0: 정지
        new Vector3(0f, 0f, 1f),                         // 1: 북 (+Z)
        new Vector3(DiagonalScale, 0f, DiagonalScale),   // 2: 북동 (+X, +Z)
        new Vector3(1f, 0f, 0f),                         // 3: 동 (+X)
        new Vector3(DiagonalScale, 0f, -DiagonalScale),  // 4: 남동 (+X, -Z)
        new Vector3(0f, 0f, -1f),                        // 5: 남 (-Z)
        new Vector3(-DiagonalScale, 0f, -DiagonalScale), // 6: 남서 (-X, -Z)
        new Vector3(-1f, 0f, 0f),                        // 7: 서 (-X)
        new Vector3(-DiagonalScale, 0f, DiagonalScale),  // 8: 북서 (-X, +Z)
    };

    /// <summary>상자 상호작용 액션: 현재 상태 유지</summary>
    private const int BoxActionNone = 0;

    /// <summary>상자 상호작용 액션: 토글 (잡기 / 내려놓기 후 자동 잠금 / 잠금 해제 시작)</summary>
    private const int BoxActionToggleGrab = 1;

    /// <summary>WASD 조작 체계의 상자 상호작용 키 (E, C)</summary>
    private static readonly Key[] WasdInteractKeys = { Key.E, Key.C };

    /// <summary>방향키 조작 체계의 상자 상호작용 키 (Space, RightCtrl, Numpad0, Enter, U)</summary>
    private static readonly Key[] ArrowInteractKeys = { Key.Space, Key.RightCtrl, Key.Numpad0, Key.Enter, Key.U };

    [Header("이동 설정")]
    [Tooltip("에이전트 이동 속도")]
    public float moveSpeed = 5.0f;

    [Header("수동 조작 (Heuristic)")]
    [Tooltip("WASD 키로 수동 조작 여부")]
    public bool useWasd;

    [Tooltip("방향키(Arrow)로 수동 조작 여부")]
    public bool useArrows;

    protected Rigidbody rb;
    protected MazeArea area;

    private BehaviorParameters behaviorParameters;
    private Collider[] cachedColliders;
    private InitialPose initialPose;

    /// <summary>현재 에이전트가 잡고 있거나 잠금 해제 채널링 중인 상자</summary>
    private MovableBox activeBox;

    /// <summary>수동 조작(Heuristic) 모드에서 Update 프레임 동안 눌린 키 입력을 보관하는 래치 변수</summary>
    private int latchedTapAction;

    /// <summary>강화학습 정책의 이전 상자 액션 (0->1 변경 순간인 Rising Edge 감지용)</summary>
    private int lastPolicyBoxAction;

    /// <summary>에이전트가 마지막으로 입력한 수평 이동 방향 (상자 앞쪽 배치용)</summary>
    private Vector3 lastMoveDirection = Vector3.forward;

    public bool UseWasd => useWasd;
    public bool UseArrows => useArrows;

    /// <summary>상자 조작 시 발생하는 소리의 주체</summary>
    public SoundSource SoundSource => MySoundSource;

    /// <summary>캐싱된 에이전트 콜라이더 배열 (물리 충돌 무시 전환 시 GC 할당 방지)</summary>
    public Collider[] Colliders => cachedColliders;

    /// <summary>런타임 최초 1회 기록된 에이전트 초기 스폰 위치/회전</summary>
    public InitialPose InitialPose
    {
        get
        {
            EnsureReferences();
            return initialPose;
        }
    }

    /// <summary>현재 에이전트가 상자를 잡고 운반 중인지 여부</summary>
    public bool IsCarryingBox => activeBox != null && activeBox.CurrentCarrier == gameObject;

    /// <summary>에이전트가 마지막으로 입력한 수평 이동 방향 (정규화 벡터)</summary>
    public Vector3 LastMoveDirection => lastMoveDirection;

    /// <summary>파생 클래스에서 정의하는 고유 소리 주체 (Player / Enemy)</summary>
    protected abstract SoundSource MySoundSource { get; }

    /// <summary>현재 에이전트가 이동 및 상자 상호작용을 수행할 수 있는지 여부</summary>
    protected virtual bool CanAct => true;

    /// <summary>수동 조작(Heuristic) 모드 여부 확인</summary>
    protected bool IsHeuristicMode => behaviorParameters != null && behaviorParameters.IsInHeuristicMode();

    /// <summary>현재 에이전트가 키보드로 수동 제어 중인지 여부</summary>
    private bool IsManualControlActive => (UseWasd || UseArrows) && IsHeuristicMode;

    // ───────────────────────────── 초기화 / 리셋 ─────────────────────────────

    /// <summary>
    /// 소속 MazeArea 참조를 주입받아 에이전트를 초기화합니다.
    /// </summary>
    /// <param name="mazeArea">에이전트가 소속된 MazeArea 인스턴스</param>
    public virtual void InitializeAgent(MazeArea mazeArea)
    {
        area = mazeArea;
        EnsureReferences();
    }

    /// <summary>
    /// ML-Agents 초기화 라이프사이클 메서드입니다.
    /// </summary>
    public override void Initialize()
    {
        EnsureReferences();
    }

    /// <summary>
    /// 필수 컴포넌트(Rigidbody, BehaviorParameters, MazeArea)를 탐색하고 물리 제약 및 초기 시작 자세를 설정합니다.
    /// </summary>
    protected virtual void EnsureReferences()
    {
        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
            rb.isKinematic = false;
        }

        if (behaviorParameters == null) behaviorParameters = GetComponent<BehaviorParameters>();
        if (area == null) area = GetComponentInParent<MazeArea>();
        if (cachedColliders == null || cachedColliders.Length == 0)
        {
            cachedColliders = GetComponentsInChildren<Collider>(true);
        }

        // 시작 좌표와 회전은 최초 런타임에 1회만 확정 기록 (재초기화 시 덮어쓰기 방지)
        initialPose.CaptureOnce(transform);
    }

    public override void OnEpisodeBegin()
    {
        area.OnAgentEpisodeBegin(this);
    }

    /// <summary>
    /// 에피소드 리셋 시 에이전트의 위치, 물리 속도 및 상자 상호작용 상태를 초기 스폰 위치로 복구합니다.
    /// </summary>
    public void ResetPosition()
    {
        EnsureReferences();
        ResetPosition(initialPose);
    }

    /// <summary>
    /// 에피소드 리셋 시 지정된 스폰 위치로 에이전트의 위치, 물리 속도 및 상자 상호작용 상태를 초기화합니다.
    /// </summary>
    public virtual void ResetPosition(InitialPose spawnPose)
    {
        EnsureReferences();
        ReleaseActiveBox();

        latchedTapAction = BoxActionNone;
        lastPolicyBoxAction = BoxActionNone;
        lastMoveDirection = Vector3.forward;

        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        spawnPose.Restore(transform, rb);
    }

    // ───────────────────────────── 액션 실행 파이프라인 ─────────────────────────────

    /// <summary>
    /// 신경망 또는 Heuristic으로부터 전달된 액션 버퍼를 수신하여 이동 및 상자 상호작용을 실행합니다.
    /// </summary>
    /// <param name="actions">수신된 액션 버퍼 (DiscreteActions[0]: 8방향 이동+정지, DiscreteActions[1]: 상자 상호작용)</param>
    public override void OnActionReceived(ActionBuffers actions)
    {
        if (!CanAct)
        {
            StopMovement();
            lastPolicyBoxAction = BoxActionNone;
            return;
        }

        ProcessBoxInteraction(actions);
        ApplyMovement(actions);
    }

    /// <summary>
    /// 이산 이동 액션(DiscreteActions[0]: 0=정지, 1~8=북부터 시계 방향 8방향)을 물리적 속도(linearVelocity)로 변환하여 적용합니다.
    /// 상자 잠금 해제 채널링 중에는 제자리 정지합니다.
    /// </summary>
    /// <param name="actions">액션 버퍼</param>
    private void ApplyMovement(ActionBuffers actions)
    {
        if (rb.isKinematic) return;

        var discrete = actions.DiscreteActions;
        int moveAction = discrete.Length > MoveActionBranch ? discrete[MoveActionBranch] : 0;
        Vector3 moveDir = (uint)moveAction < (uint)MoveDirections.Length
            ? MoveDirections[moveAction]
            : Vector3.zero;

        if (moveDir.sqrMagnitude > 0.0001f)
        {
            lastMoveDirection = moveDir;
        }

        // 상자 잠금 해제 중에는 움직이지 못하도록 속도 0 적용
        float speed = IsChannelingBox() ? 0f : moveSpeed;
        rb.linearVelocity = new Vector3(moveDir.x * speed, rb.linearVelocity.y, moveDir.z * speed);
    }

    private void StopMovement()
    {
        if (rb == null || rb.isKinematic) return;
        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
    }

    /// <summary>
    /// 수신된 이산 액션을 해석하여 상자 상호작용을 처리합니다.
    /// </summary>
    /// <param name="actions">액션 버퍼</param>
    private void ProcessBoxInteraction(ActionBuffers actions)
    {
        int boxAction = ReadPolicyBoxAction(actions);
        HandleBoxInteraction(boxAction);
    }

    /// <summary>
    /// 이산 액션 브랜치로부터 상자 상호작용 액션을 읽어옵니다.
    /// 연속 액션 반복 실행 환경에서 0 -> 1 로 전환되는 첫 프레임(Rising edge)에만 1회성 트리거로 해석합니다.
    /// </summary>
    /// <param name="actions">액션 버퍼</param>
    /// <returns>유효 액션 ID (BoxActionNone 또는 BoxActionToggleGrab)</returns>
    private int ReadPolicyBoxAction(ActionBuffers actions)
    {
        int raw = actions.DiscreteActions.Length > BoxActionBranch
            ? actions.DiscreteActions[BoxActionBranch]
            : BoxActionNone;

        int effective = (raw == BoxActionToggleGrab && lastPolicyBoxAction != BoxActionToggleGrab)
            ? BoxActionToggleGrab
            : BoxActionNone;

        lastPolicyBoxAction = raw;
        return effective;
    }

    private void HandleBoxInteraction(int actionType)
    {
        RefreshActiveBox();
        if (actionType == BoxActionNone) return;

        // 1. 이미 상자를 운반 중인 경우: 상호작용 시 내려놓고 자동 잠금(Lock)
        if (IsCarryingBox)
        {
            ReleaseActiveBox();
            return;
        }

        // 2. 가장 가까운 상자 탐색 및 사거리/시야선 검증
        MovableBox box = area.GetClosestBox(transform.position);
        if (box == null || !box.IsInRange(transform.position))
        {
            ReleaseActiveBox();
            return;
        }

        activeBox = box;

        // 3. 잠기지 않은 상자: 잡아서 운반(Grab) 시작 / 잠긴 상자: 자동 채널링 잠금 해제 시작
        if (!box.IsLocked)
        {
            box.TryGrab(gameObject);
        }
        else
        {
            box.StartChannelUnlock(gameObject, MySoundSource);
        }
    }

    private void RefreshActiveBox()
    {
        if (activeBox != null && activeBox.CurrentCarrier != gameObject && activeBox.CurrentUnlocker != gameObject)
        {
            activeBox = null;
        }
    }

    private void ReleaseActiveBox()
    {
        if (activeBox == null) return;
        activeBox.StopGrab(gameObject);
        activeBox.CancelChannelUnlock(gameObject);
        activeBox = null;
    }

    private bool IsChannelingBox()
    {
        return activeBox != null && activeBox.IsLocked && activeBox.CurrentUnlocker == gameObject;
    }

    // ───────────────────────────── 관측 도우미 (Observations) ─────────────────────────────

    /// <summary>
    /// 대상 트랜스폼이 에이전트의 360도 시야 반경 및 시야선(Line of Sight, 벽에 의한 차폐 없음) 내에 있는지 검사합니다.
    /// </summary>
    /// <param name="target">검사 대상 트랜스폼</param>
    /// <param name="maxDistance">최대 시야 거리 (기본값: 25m)</param>
    /// <returns>시야선 내에 가려짐 없이 위치하면 true</returns>
    public bool IsTargetInSight(Transform target, float maxDistance = 25f)
    {
        if (target == null) return false;

        Vector3 origin = transform.position + Vector3.up * 0.5f;
        Vector3 targetPos = target.position + Vector3.up * 0.5f;
        Vector3 delta = targetPos - origin;
        float sqrDist = delta.sqrMagnitude;
        if (sqrDist > maxDistance * maxDistance) return false;

        // 1. Wall 레이어 차폐 검사
        if (Physics.Linecast(origin, targetPos, MazeArea.WallLayerMask, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        // 2. 상자(MovableBox, Default 레이어) 차폐 검사
        if (area != null && sqrDist > 0.0001f)
        {
            float dist = Mathf.Sqrt(sqrDist);
            Ray ray = new Ray(origin, delta / dist);
            var boxes = area.boxes;
            for (int i = 0; i < boxes.Count; i++)
            {
                MovableBox box = boxes[i];
                if (box != null && box.BlocksLineOfSight(ray, dist)) return false;
            }
        }

        return true;
    }

    /// <summary>
    /// 에이전트가 현재 상자를 잡고 운반 중인지 여부(1차원)를 벡터 센서에 추가합니다.
    /// </summary>
    /// <param name="sensor">관측 데이터를 기록할 벡터 센서</param>
    protected void AddBoxCarryObservation(VectorSensor sensor)
    {
        sensor.AddObservation(IsCarryingBox ? 1.0f : 0.0f);
    }

    /// <summary>
    /// 미니맵 정보로 본인 맵 로컬 위치 (x, z) 2차원과 탈출문 2개의 상대 위치 (dx, dz) 4차원(총 6차원)을
    /// [-1, 1] 범위로 정규화하여 벡터 센서에 추가합니다. (열쇠 위치는 포함하지 않음)
    /// </summary>
    /// <param name="sensor">관측 데이터를 기록할 벡터 센서</param>
    protected void AddMinimapObservations(VectorSensor sensor)
    {
        if (area == null)
        {
            for (int i = 0; i < 2 + MinimapDoorSlots * 2; i++)
            {
                sensor.AddObservation(0f);
            }
            return;
        }

        float halfSize = Mathf.Max(1f, area.arenaHalfSize);
        float fullSpan = halfSize * 2f;

        // 1. 본인 맵 로컬 위치 (2차원, [-1, 1])
        Vector3 selfLocal = area.transform.InverseTransformPoint(transform.position);
        sensor.AddObservation(Mathf.Clamp(selfLocal.x / halfSize, -1f, 1f));
        sensor.AddObservation(Mathf.Clamp(selfLocal.z / halfSize, -1f, 1f));

        // 2. 탈출문 2개 상대 위치 (4차원, [-1, 1])
        var doors = area.doors;
        for (int i = 0; i < MinimapDoorSlots; i++)
        {
            if (doors != null && i < doors.Count && doors[i] != null)
            {
                Vector3 doorLocal = area.transform.InverseTransformPoint(doors[i].transform.position);
                sensor.AddObservation(Mathf.Clamp((doorLocal.x - selfLocal.x) / fullSpan, -1f, 1f));
                sensor.AddObservation(Mathf.Clamp((doorLocal.z - selfLocal.z) / fullSpan, -1f, 1f));
            }
            else
            {
                sensor.AddObservation(0f);
                sensor.AddObservation(0f);
            }
        }
    }

    /// <summary>
    /// 상대방이 낸 소리 정보를 센서에 추가합니다. (상대 위치 3차원 + 잔여 시간 비율 1차원 = 총 4차원)
    /// </summary>
    protected void AddSoundObservation(VectorSensor sensor, SoundSource heardSource)
    {
        if (area.TryGetSound(heardSource, out Vector3 soundPos, out float remaining))
        {
            sensor.AddObservation((soundPos - transform.position) * ObservationPositionScale);
            sensor.AddObservation(remaining / Mathf.Max(0.01f, area.soundDuration));
        }
        else
        {
            sensor.AddObservation(Vector3.zero);
            sensor.AddObservation(0f);
        }
    }

    // ───────────────────────────── 수동 조작 (Heuristic) ─────────────────────────────

    private void Update()
    {
        if (!IsManualControlActive)
        {
            latchedTapAction = BoxActionNone;
            return;
        }

        var kb = Keyboard.current;
        if (kb == null) return;

        if ((useWasd && AnyKeyPressedThisFrame(kb, WasdInteractKeys))
            || (useArrows && AnyKeyPressedThisFrame(kb, ArrowInteractKeys)))
        {
            latchedTapAction = BoxActionToggleGrab;
        }
    }

    private static bool AnyKeyPressedThisFrame(Keyboard kb, Key[] keys)
    {
        for (int i = 0; i < keys.Length; i++)
        {
            if (kb[keys[i]].wasPressedThisFrame) return true;
        }
        return false;
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var discrete = actionsOut.DiscreteActions;
        if (discrete.Length > MoveActionBranch)
        {
            discrete[MoveActionBranch] = ReadKeyboardMoveAction();
        }
        if (discrete.Length > BoxActionBranch)
        {
            discrete[BoxActionBranch] = latchedTapAction;
        }
        latchedTapAction = BoxActionNone;
    }

    private int ReadKeyboardMoveAction()
    {
        var kb = Keyboard.current;
        if (kb == null) return 0;

        int x = 0;
        int z = 0;

        if (useWasd)
        {
            x += AxisInt(kb.dKey, kb.aKey);
            z += AxisInt(kb.wKey, kb.sKey);
        }

        if (useArrows)
        {
            x += AxisInt(kb.rightArrowKey, kb.leftArrowKey);
            z += AxisInt(kb.upArrowKey, kb.downArrowKey);
        }

        x = Mathf.Clamp(x, -1, 1);
        z = Mathf.Clamp(z, -1, 1);

        if (z > 0) return x > 0 ? 2 : (x < 0 ? 8 : 1);
        if (z < 0) return x > 0 ? 4 : (x < 0 ? 6 : 5);
        return x > 0 ? 3 : (x < 0 ? 7 : 0);
    }

    private static int AxisInt(KeyControl positive, KeyControl negative)
    {
        return (positive.isPressed ? 1 : 0) - (negative.isPressed ? 1 : 0);
    }
}
