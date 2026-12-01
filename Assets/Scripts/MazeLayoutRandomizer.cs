using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 미로 환경(MazeArea)의 후보 벽(RandomWalls) 및 후보 상자(RandomBoxes)를
/// 에피소드마다 무작위로 활성화/비활성화하는 컴포넌트입니다.
/// 180도 점대칭 페어링, 2D 격자 BFS 기반 도달 가능성(갇힘 방지) 검증,
/// 벽-상자 겹침 제거, 시드 풀 및 유지 주기를 통한 학습 안정화 기능을 제공합니다.
/// </summary>
public class MazeLayoutRandomizer : MonoBehaviour
{
    private struct ToggleUnit
    {
        public int FirstIndex;
        public int SecondIndex;

        public ToggleUnit(int firstIndex, int secondIndex = -1)
        {
            FirstIndex = firstIndex;
            SecondIndex = secondIndex;
        }
    }

    private const int DefaultSeedPoolPrime = 10007;
    private const int DefaultSeedPoolOffset = 31;
    private const int WaypointSearchMaxRadius = 8;

    [Header("랜덤 그룹 컨테이너")]
    [Tooltip("에피소드마다 무작위로 On/Off할 후보 벽 루트 (미지정 시 RandomWalls 자동 탐색)")]
    public Transform randomWallsRoot;

    [Tooltip("에피소드마다 무작위로 On/Off할 후보 상자 루트 (미지정 시 RandomBoxes 자동 탐색)")]
    public Transform randomBoxesRoot;

    [Header("벽 랜덤 설정")]
    [Tooltip("후보 벽의 무작위 활성화/비활성화 적용 여부")]
    public bool randomizeWalls = true;

    [Tooltip("활성화할 후보 벽(또는 대칭 쌍) 비율 하한")]
    [Range(0f, 1f)]
    public float wallActiveRatioMin = 0.3f;

    [Tooltip("활성화할 후보 벽(또는 대칭 쌍) 비율 상한")]
    [Range(0f, 1f)]
    public float wallActiveRatioMax = 0.7f;

    [Tooltip("원점 기준 180도 점대칭 위치에 있는 벽 2개를 자동으로 묶어 함께 토글합니다")]
    public bool enforceWallSymmetry = false;

    [Header("상자 랜덤 설정")]
    [Tooltip("후보 상자의 무작위 활성화/비활성화 적용 여부")]
    public bool randomizeBoxes = true;

    [Tooltip("활성화할 후보 상자(또는 대칭 쌍) 비율 하한")]
    [Range(0f, 1f)]
    public float boxActiveRatioMin = 0.3f;

    [Tooltip("활성화할 후보 상자(또는 대칭 쌍) 비율 상한")]
    [Range(0f, 1f)]
    public float boxActiveRatioMax = 0.7f;

    [Tooltip("원점 기준 180도 점대칭 위치에 있는 상자 2개를 자동으로 묶어 함께 토글합니다")]
    public bool enforceBoxSymmetry = false;

    [Tooltip("활성화된 벽과 물리적으로 겹치는 후보 상자는 자동으로 비활성화합니다")]
    public bool disableBoxesOverlappingWalls = true;

    [Header("연결성 검증 (갇힘 방지)")]
    [Tooltip("에이전트/열쇠/탈출문이 모두 연결되어 있는지 2D 격자 BFS로 검증합니다")]
    public bool validateReachability = true;

    [Tooltip("미로 내부 절반 크기 (m, 50x50m 맵이면 25)")]
    public float arenaHalfSize = 25f;

    [Tooltip("연결성 검증용 2D 격자 한 칸 크기 (m)")]
    public float gridCellSize = 1.0f;

    [Tooltip("에이전트 통과 여유 반경 (캡슐 반경 0.5m + 여유 0.2m)")]
    public float agentClearanceRadius = 0.7f;

    [Tooltip("연결성 검증 실패 시 재추첨 최대 시도 횟수")]
    public int maxValidationAttempts = 30;

    [Tooltip("180도 점대칭 쌍 자동 매칭 허용 오차 (m)")]
    public float symmetryTolerance = 2.0f;

    [Header("시드 / 학습 안정화 설정")]
    [Tooltip("0 이하이면 완전 무작위, 양수이면 1..N개 고정 시드 풀에서만 선택해 학습 난이도를 제한합니다")]
    public int seedPoolSize = 0;

    [Tooltip("동일한 배치를 유지할 에피소드 수 (1이면 매 에피소드 변경)")]
    public int episodesPerLayout = 1;

    [Tooltip("0 이상이면 해당 고정 시드만 사용하여 결정론적 배치를 적용합니다 (디버그/평가용)")]
    public int fixedSeed = -1;

    private MazeArea area;

    private readonly List<GameObject> wallCandidates = new List<GameObject>();
    private readonly List<GameObject> boxCandidates = new List<GameObject>();
    private readonly List<ToggleUnit> wallUnits = new List<ToggleUnit>();
    private readonly List<ToggleUnit> boxUnits = new List<ToggleUnit>();
    private readonly List<int> waypointCells = new List<int>();
    private readonly Collider[] overlapScratch = new Collider[1];

    private int gridSize;
    private float actualCellSize;
    private bool[] staticBlockedGrid;
    private int[][] wallCandidateBlockedCells;
    private bool[] tempBlocked;
    private bool[] visited;
    private int[] bfsQueue;

    private bool[] wallActiveBuffer;
    private bool[] boxActiveBuffer;
    private bool[] lastWallStates;
    private bool[] lastBoxStates;
    private int[] shuffleOrderBuffer;

    private bool cacheBuilt;
    private bool hasAppliedLayout;
    private int episodesSinceLastLayout;
    private bool fallbackWarned;

    private void Awake()
    {
        if (area == null) area = GetComponent<MazeArea>();
    }

    /// <summary>
    /// 소속 MazeArea를 연결하고 후보 그룹 및 연결성 검증용 2D 격자 캐시를 구축합니다.
    /// </summary>
    public void Initialize(MazeArea mazeArea)
    {
        area = mazeArea != null ? mazeArea : GetComponent<MazeArea>();
        RebuildCache();
    }

    /// <summary>
    /// 후보 벽/상자 목록, 대칭 쌍, 고정 벽 및 웨이포인트 격자 데이터를 다시 구축합니다.
    /// </summary>
    public void RebuildCache()
    {
        if (area == null) area = GetComponent<MazeArea>();
        if (area == null) return;

        ResolveRandomRoots();
        CollectDirectChildren(randomWallsRoot, wallCandidates);
        CollectDirectChildren(randomBoxesRoot, boxCandidates);

        BuildToggleUnits(wallCandidates, enforceWallSymmetry, wallUnits);
        BuildToggleUnits(boxCandidates, enforceBoxSymmetry, boxUnits);

        BakeNavigationGrid();

        wallActiveBuffer = new bool[wallCandidates.Count];
        boxActiveBuffer = new bool[boxCandidates.Count];
        lastWallStates = new bool[wallCandidates.Count];
        lastBoxStates = new bool[boxCandidates.Count];

        int maxUnits = Mathf.Max(wallUnits.Count, boxUnits.Count);
        shuffleOrderBuffer = new int[maxUnits];

        hasAppliedLayout = false;
        episodesSinceLastLayout = 0;
        fallbackWarned = false;
        cacheBuilt = true;
    }

    /// <summary>
    /// 에피소드 시작/리셋 시 설정된 규칙에 따라 벽과 상자의 활성 상태를 무작위로 갱신합니다.
    /// </summary>
    public void ApplyForNextEpisode()
    {
        EnsureCacheBuilt();
        if (area == null) return;

        int repeatCount = Mathf.Max(1, episodesPerLayout);
        if (hasAppliedLayout && repeatCount > 1 && episodesSinceLastLayout < repeatCount)
        {
            episodesSinceLastLayout++;
            ApplyStates(wallCandidates, lastWallStates);
            ApplyStates(boxCandidates, lastBoxStates);
            Physics.SyncTransforms();
            return;
        }

        int seed = SelectSeed();
        var rng = new System.Random(seed);

        ApplyRandomizedLayout(rng, logFallbackWarning: true);

        for (int i = 0; i < wallActiveBuffer.Length; i++) lastWallStates[i] = wallActiveBuffer[i];
        for (int i = 0; i < boxActiveBuffer.Length; i++) lastBoxStates[i] = boxActiveBuffer[i];

        hasAppliedLayout = true;
        episodesSinceLastLayout = 1;
    }

    private void EnsureCacheBuilt()
    {
        if (!cacheBuilt)
        {
            RebuildCache();
        }
    }

    private void ResolveRandomRoots()
    {
        Transform areaRoot = area.transform;
        if (randomWallsRoot == null || !IsSubtreeOf(randomWallsRoot, areaRoot))
        {
            randomWallsRoot = areaRoot.Find("RandomWalls");
        }
        if (randomBoxesRoot == null || !IsSubtreeOf(randomBoxesRoot, areaRoot))
        {
            randomBoxesRoot = areaRoot.Find("RandomBoxes");
        }
    }

    private static bool IsSubtreeOf(Transform candidate, Transform root)
    {
        return candidate != null && root != null && (candidate == root || candidate.IsChildOf(root));
    }

    private static void CollectDirectChildren(Transform root, List<GameObject> results)
    {
        results.Clear();
        if (root == null) return;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child != null)
            {
                results.Add(child.gameObject);
            }
        }
    }

    private void BuildToggleUnits(List<GameObject> candidates, bool enforceSymmetry, List<ToggleUnit> units)
    {
        units.Clear();
        int count = candidates.Count;
        if (count == 0) return;

        if (!enforceSymmetry)
        {
            for (int i = 0; i < count; i++)
            {
                units.Add(new ToggleUnit(i));
            }
            return;
        }

        Vector2[] localPositions = new Vector2[count];
        bool[] matched = new bool[count];
        for (int i = 0; i < count; i++)
        {
            Vector3 localPos = area.transform.InverseTransformPoint(candidates[i].transform.position);
            localPositions[i] = new Vector2(localPos.x, localPos.z);
        }

        float tolerance = Mathf.Max(0f, symmetryTolerance);
        for (int i = 0; i < count; i++)
        {
            if (matched[i]) continue;

            int bestPartner = -1;
            float bestDist = tolerance;
            Vector2 targetOpposite = -localPositions[i];

            for (int j = i + 1; j < count; j++)
            {
                if (matched[j]) continue;

                float dist = Vector2.Distance(localPositions[j], targetOpposite);
                if (dist <= bestDist)
                {
                    bestDist = dist;
                    bestPartner = j;
                }
            }

            matched[i] = true;
            if (bestPartner >= 0)
            {
                matched[bestPartner] = true;
                units.Add(new ToggleUnit(i, bestPartner));
            }
            else
            {
                units.Add(new ToggleUnit(i));
            }
        }
    }

    private void BakeNavigationGrid()
    {
        float halfSize = Mathf.Max(1f, arenaHalfSize);
        float targetCell = Mathf.Max(0.25f, gridCellSize);
        gridSize = Mathf.Max(8, Mathf.RoundToInt((halfSize * 2f) / targetCell));
        actualCellSize = (halfSize * 2f) / gridSize;

        int totalCells = gridSize * gridSize;
        staticBlockedGrid = new bool[totalCells];
        tempBlocked = new bool[totalCells];
        visited = new bool[totalCells];
        bfsQueue = new int[totalCells];

        var blockedSet = new HashSet<int>();
        if (area.WallsRoot != null)
        {
            RasterizeObjectColliders(area.WallsRoot, blockedSet, randomWallsRoot);
            foreach (int cellIndex in blockedSet)
            {
                staticBlockedGrid[cellIndex] = true;
            }
        }

        wallCandidateBlockedCells = new int[wallCandidates.Count][];
        for (int i = 0; i < wallCandidates.Count; i++)
        {
            blockedSet.Clear();
            RasterizeObjectColliders(wallCandidates[i].transform, blockedSet);
            wallCandidateBlockedCells[i] = new int[blockedSet.Count];
            blockedSet.CopyTo(wallCandidateBlockedCells[i]);
        }

        BakeWaypoints();
    }

    private void BakeWaypoints()
    {
        waypointCells.Clear();
        var seen = new HashSet<int>();

        if (area.player != null)
        {
            Vector3 playerPos = Application.isPlaying ? area.player.InitialPose.Position : area.player.transform.position;
            AddWaypointCell(playerPos, seen);
        }

        if (area.enemy != null)
        {
            Vector3 enemyPos = Application.isPlaying ? area.enemy.InitialPose.Position : area.enemy.transform.position;
            AddWaypointCell(enemyPos, seen);
        }

        for (int i = 0; i < area.keys.Count; i++)
        {
            if (area.keys[i] != null)
            {
                AddWaypointCell(area.keys[i].transform.position, seen);
            }
        }

        for (int i = 0; i < area.doors.Count; i++)
        {
            if (area.doors[i] != null)
            {
                AddWaypointCell(area.doors[i].transform.position, seen);
            }
        }
    }

    private void AddWaypointCell(Vector3 worldPos, HashSet<int> seen)
    {
        int cellIndex = FindNearestWalkableCell(worldPos);
        if (cellIndex >= 0 && seen.Add(cellIndex))
        {
            waypointCells.Add(cellIndex);
        }
    }

    private int FindNearestWalkableCell(Vector3 worldPos)
    {
        Vector3 local = area.transform.InverseTransformPoint(worldPos);
        int baseGx = WorldLocalToGridIndex(local.x);
        int baseGz = WorldLocalToGridIndex(local.z);
        int baseCell = baseGz * gridSize + baseGx;

        if (!staticBlockedGrid[baseCell]) return baseCell;

        int bestCell = -1;
        float bestScore = float.MaxValue;

        for (int radius = 1; radius <= WaypointSearchMaxRadius; radius++)
        {
            int minGx = Mathf.Max(0, baseGx - radius);
            int maxGx = Mathf.Min(gridSize - 1, baseGx + radius);
            int minGz = Mathf.Max(0, baseGz - radius);
            int maxGz = Mathf.Min(gridSize - 1, baseGz + radius);

            for (int gz = minGz; gz <= maxGz; gz++)
            {
                for (int gx = minGx; gx <= maxGx; gx++)
                {
                    if (Mathf.Max(Mathf.Abs(gx - baseGx), Mathf.Abs(gz - baseGz)) != radius) continue;

                    int idx = gz * gridSize + gx;
                    if (staticBlockedGrid[idx]) continue;

                    Vector2 cellCenter = GridIndexToLocalXZ(gx, gz);
                    float distSq = (gx - baseGx) * (gx - baseGx) + (gz - baseGz) * (gz - baseGz);
                    float centerBias = cellCenter.sqrMagnitude * 0.0001f;
                    float score = distSq + centerBias;

                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestCell = idx;
                    }
                }
            }

            if (bestCell >= 0) return bestCell;
        }

        return baseCell;
    }

    private void RasterizeObjectColliders(Transform root, HashSet<int> blockedCells, Transform excludedSubtree = null)
    {
        if (root == null) return;

        Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider col = colliders[i];
            if (col == null || !col.enabled || col.isTrigger) continue;
            if (excludedSubtree != null && (col.transform == excludedSubtree || col.transform.IsChildOf(excludedSubtree))) continue;

            if (col is BoxCollider boxCol)
            {
                RasterizeBoxCollider(boxCol, blockedCells);
            }
            else if (col.gameObject.activeInHierarchy)
            {
                RasterizeBoundsFallback(col.bounds, blockedCells);
            }
        }
    }

    private void RasterizeBoxCollider(BoxCollider bc, HashSet<int> blockedCells)
    {
        Vector3 halfSize = bc.size * 0.5f;
        if (halfSize.x <= 0f || halfSize.y <= 0f || halfSize.z <= 0f) return;

        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float minZ = float.MaxValue;
        float maxZ = float.MinValue;

        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sy = -1; sy <= 1; sy += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 localCorner = bc.center + new Vector3(halfSize.x * sx, halfSize.y * sy, halfSize.z * sz);
                    Vector3 worldCorner = bc.transform.TransformPoint(localCorner);
                    Vector3 areaLocal = area.transform.InverseTransformPoint(worldCorner);

                    if (areaLocal.x < minX) minX = areaLocal.x;
                    if (areaLocal.x > maxX) maxX = areaLocal.x;
                    if (areaLocal.z < minZ) minZ = areaLocal.z;
                    if (areaLocal.z > maxZ) maxZ = areaLocal.z;
                }
            }
        }

        float clearance = Mathf.Max(0f, agentClearanceRadius);
        float clearanceSq = clearance * clearance;

        int minGx = WorldLocalToGridIndex(minX - clearance);
        int maxGx = WorldLocalToGridIndex(maxX + clearance);
        int minGz = WorldLocalToGridIndex(minZ - clearance);
        int maxGz = WorldLocalToGridIndex(maxZ + clearance);

        Vector3 boxCenterWorld = bc.transform.TransformPoint(bc.center);
        float areaLocalY = area.transform.InverseTransformPoint(boxCenterWorld).y;
        Vector3 boxMin = bc.center - halfSize;
        Vector3 boxMax = bc.center + halfSize;

        for (int gz = minGz; gz <= maxGz; gz++)
        {
            for (int gx = minGx; gx <= maxGx; gx++)
            {
                Vector2 cellXZ = GridIndexToLocalXZ(gx, gz);
                Vector3 cellWorld = area.transform.TransformPoint(new Vector3(cellXZ.x, areaLocalY, cellXZ.y));
                Vector3 localInBox = bc.transform.InverseTransformPoint(cellWorld);

                Vector3 clamped = new Vector3(
                    Mathf.Clamp(localInBox.x, boxMin.x, boxMax.x),
                    Mathf.Clamp(localInBox.y, boxMin.y, boxMax.y),
                    Mathf.Clamp(localInBox.z, boxMin.z, boxMax.z)
                );

                Vector3 closestWorld = bc.transform.TransformPoint(clamped);
                Vector3 closestAreaLocal = area.transform.InverseTransformPoint(closestWorld);

                float dx = closestAreaLocal.x - cellXZ.x;
                float dz = closestAreaLocal.z - cellXZ.y;
                if (dx * dx + dz * dz <= clearanceSq)
                {
                    blockedCells.Add(gz * gridSize + gx);
                }
            }
        }
    }

    private void RasterizeBoundsFallback(Bounds worldBounds, HashSet<int> blockedCells)
    {
        Vector3 minLocal = area.transform.InverseTransformPoint(worldBounds.min);
        Vector3 maxLocal = area.transform.InverseTransformPoint(worldBounds.max);

        float minX = Mathf.Min(minLocal.x, maxLocal.x);
        float maxX = Mathf.Max(minLocal.x, maxLocal.x);
        float minZ = Mathf.Min(minLocal.z, maxLocal.z);
        float maxZ = Mathf.Max(minLocal.z, maxLocal.z);

        float clearance = Mathf.Max(0f, agentClearanceRadius);
        int minGx = WorldLocalToGridIndex(minX - clearance);
        int maxGx = WorldLocalToGridIndex(maxX + clearance);
        int minGz = WorldLocalToGridIndex(minZ - clearance);
        int maxGz = WorldLocalToGridIndex(maxZ + clearance);

        for (int gz = minGz; gz <= maxGz; gz++)
        {
            for (int gx = minGx; gx <= maxGx; gx++)
            {
                blockedCells.Add(gz * gridSize + gx);
            }
        }
    }

    private int WorldLocalToGridIndex(float coord)
    {
        int index = Mathf.FloorToInt((coord + arenaHalfSize) / actualCellSize);
        return Mathf.Clamp(index, 0, gridSize - 1);
    }

    private Vector2 GridIndexToLocalXZ(int gx, int gz)
    {
        return new Vector2(
            -arenaHalfSize + (gx + 0.5f) * actualCellSize,
            -arenaHalfSize + (gz + 0.5f) * actualCellSize
        );
    }

    private int SelectSeed()
    {
        if (fixedSeed >= 0) return fixedSeed;

        if (seedPoolSize > 0)
        {
            int seedIndex = UnityEngine.Random.Range(0, seedPoolSize);
            return DefaultSeedPoolPrime * (seedIndex + 1) + DefaultSeedPoolOffset;
        }

        return UnityEngine.Random.Range(0, int.MaxValue);
    }

    private void ApplyRandomizedLayout(System.Random rng, bool logFallbackWarning)
    {
        RollWalls(rng, logFallbackWarning);
        Physics.SyncTransforms();

        RollBoxes(rng);
        Physics.SyncTransforms();
    }

    private void RollWalls(System.Random rng, bool logFallbackWarning)
    {
        if (!randomizeWalls || wallCandidates.Count == 0)
        {
            for (int i = 0; i < wallCandidates.Count; i++)
            {
                wallActiveBuffer[i] = wallCandidates[i].activeSelf;
            }
            return;
        }

        int attempts = Mathf.Max(1, maxValidationAttempts);
        bool foundValid = false;

        for (int attempt = 0; attempt < attempts; attempt++)
        {
            SampleActiveUnits(wallUnits, wallActiveRatioMin, wallActiveRatioMax, rng, wallActiveBuffer);
            if (!validateReachability || IsLayoutReachable(wallActiveBuffer))
            {
                foundValid = true;
                break;
            }
        }

        if (!foundValid)
        {
            for (int i = 0; i < wallActiveBuffer.Length; i++) wallActiveBuffer[i] = false;
            if (logFallbackWarning && !fallbackWarned)
            {
                fallbackWarned = true;
                Debug.LogWarning("[MazeLayoutRandomizer] 유효한 연결 경로를 가진 벽 조합을 찾지 못해 모든 후보 벽을 비활성화했습니다.", this);
            }
        }

        ApplyStates(wallCandidates, wallActiveBuffer);
    }

    private void RollBoxes(System.Random rng)
    {
        if (!randomizeBoxes || boxCandidates.Count == 0)
        {
            for (int i = 0; i < boxCandidates.Count; i++)
            {
                boxActiveBuffer[i] = boxCandidates[i].activeSelf;
            }
            return;
        }

        SampleActiveUnits(boxUnits, boxActiveRatioMin, boxActiveRatioMax, rng, boxActiveBuffer);

        if (disableBoxesOverlappingWalls && MazeArea.WallLayerMask != 0)
        {
            for (int u = 0; u < boxUnits.Count; u++)
            {
                ToggleUnit unit = boxUnits[u];
                bool isActive = boxActiveBuffer[unit.FirstIndex];
                if (!isActive) continue;

                bool overlaps = DoesCandidateOverlapWalls(boxCandidates[unit.FirstIndex])
                    || (unit.SecondIndex >= 0 && DoesCandidateOverlapWalls(boxCandidates[unit.SecondIndex]));

                if (overlaps)
                {
                    boxActiveBuffer[unit.FirstIndex] = false;
                    if (unit.SecondIndex >= 0) boxActiveBuffer[unit.SecondIndex] = false;
                }
            }
        }

        ApplyStates(boxCandidates, boxActiveBuffer);
    }

    private void SampleActiveUnits(List<ToggleUnit> units, float ratioMin, float ratioMax, System.Random rng, bool[] activeOut)
    {
        for (int i = 0; i < activeOut.Length; i++) activeOut[i] = false;
        if (units.Count == 0) return;

        float minR = Mathf.Clamp01(Mathf.Min(ratioMin, ratioMax));
        float maxR = Mathf.Clamp01(Mathf.Max(ratioMin, ratioMax));
        int minUnits = Mathf.RoundToInt(units.Count * minR);
        int maxUnits = Mathf.RoundToInt(units.Count * maxR);
        int targetUnits = Mathf.Clamp(rng.Next(minUnits, maxUnits + 1), 0, units.Count);

        for (int i = 0; i < units.Count; i++) shuffleOrderBuffer[i] = i;
        for (int i = units.Count - 1; i > 0; i--)
        {
            int swapIndex = rng.Next(0, i + 1);
            int tmp = shuffleOrderBuffer[i];
            shuffleOrderBuffer[i] = shuffleOrderBuffer[swapIndex];
            shuffleOrderBuffer[swapIndex] = tmp;
        }

        for (int i = 0; i < targetUnits; i++)
        {
            ToggleUnit unit = units[shuffleOrderBuffer[i]];
            activeOut[unit.FirstIndex] = true;
            if (unit.SecondIndex >= 0) activeOut[unit.SecondIndex] = true;
        }
    }

    private bool DoesCandidateOverlapWalls(GameObject candidate)
    {
        if (candidate == null) return false;

        BoxCollider[] boxColliders = candidate.GetComponentsInChildren<BoxCollider>(true);
        for (int i = 0; i < boxColliders.Length; i++)
        {
            BoxCollider bc = boxColliders[i];
            if (bc == null || !bc.enabled || bc.isTrigger) continue;

            Vector3 lossy = bc.transform.lossyScale;
            Vector3 absScale = new Vector3(Mathf.Abs(lossy.x), Mathf.Abs(lossy.y), Mathf.Abs(lossy.z));
            Vector3 halfExtents = Vector3.Scale(bc.size * 0.5f, absScale) * 0.96f;
            if (halfExtents.x <= 0.001f || halfExtents.y <= 0.001f || halfExtents.z <= 0.001f) continue;

            Vector3 worldCenter = bc.transform.TransformPoint(bc.center);
            int hitCount = Physics.OverlapBoxNonAlloc(
                worldCenter,
                halfExtents,
                overlapScratch,
                bc.transform.rotation,
                MazeArea.WallLayerMask,
                QueryTriggerInteraction.Ignore
            );

            if (hitCount > 0) return true;
        }

        return false;
    }

    private bool IsLayoutReachable(bool[] wallActive)
    {
        if (waypointCells.Count <= 1) return true;

        System.Array.Copy(staticBlockedGrid, tempBlocked, staticBlockedGrid.Length);
        for (int i = 0; i < wallActive.Length; i++)
        {
            if (!wallActive[i]) continue;
            int[] cells = wallCandidateBlockedCells[i];
            for (int c = 0; c < cells.Length; c++)
            {
                tempBlocked[cells[c]] = true;
            }
        }

        for (int i = 0; i < waypointCells.Count; i++)
        {
            if (tempBlocked[waypointCells[i]]) return false;
        }

        System.Array.Clear(visited, 0, visited.Length);

        int startCell = waypointCells[0];
        int head = 0;
        int tail = 0;
        bfsQueue[tail++] = startCell;
        visited[startCell] = true;

        while (head < tail)
        {
            int current = bfsQueue[head++];
            int gx = current % gridSize;
            int gz = current / gridSize;

            if (gx > 0) TryEnqueue(current - 1, ref tail);
            if (gx + 1 < gridSize) TryEnqueue(current + 1, ref tail);
            if (gz > 0) TryEnqueue(current - gridSize, ref tail);
            if (gz + 1 < gridSize) TryEnqueue(current + gridSize, ref tail);
        }

        for (int i = 0; i < waypointCells.Count; i++)
        {
            if (!visited[waypointCells[i]]) return false;
        }

        return true;
    }

    private void TryEnqueue(int neighbor, ref int tail)
    {
        if (tempBlocked[neighbor] || visited[neighbor]) return;
        visited[neighbor] = true;
        bfsQueue[tail++] = neighbor;
    }

    private static void ApplyStates(List<GameObject> candidates, bool[] states)
    {
        for (int i = 0; i < candidates.Count; i++)
        {
            GameObject go = candidates[i];
            if (go != null && go.activeSelf != states[i])
            {
                go.SetActive(states[i]);
            }
        }
    }

    // ───────────────────────────── 에디터 미리보기 / 검증 도구 ─────────────────────────────

    /// <summary>
    /// 현재 씬에서 랜덤 배치를 즉시 1회 미리보기합니다.
    /// </summary>
    [ContextMenu("Preview Random Layout")]
    public void PreviewRandomLayout()
    {
        if (area == null) area = GetComponent<MazeArea>();
        if (area != null) area.SetupReferences();
        RebuildCache();

        int seed = SelectSeed();
        var rng = new System.Random(seed);
        ApplyRandomizedLayout(rng, logFallbackWarning: true);

        int activeWalls = CountActive(wallActiveBuffer);
        int activeBoxes = CountActive(boxActiveBuffer);
        Debug.Log($"[MazeLayoutRandomizer] 미리보기 적용 (seed={seed}) — 활성 벽 {activeWalls}/{wallCandidates.Count}, 활성 상자 {activeBoxes}/{boxCandidates.Count}", this);
    }

    /// <summary>
    /// 맵 편집을 위해 RandomWalls 및 RandomBoxes의 모든 후보 오브젝트를 다시 활성화합니다.
    /// </summary>
    [ContextMenu("Enable All Candidates")]
    public void EnableAllCandidates()
    {
        if (area == null) area = GetComponent<MazeArea>();
        if (area == null) return;

        ResolveRandomRoots();
        SetAllChildrenActive(randomWallsRoot, true);
        SetAllChildrenActive(randomBoxesRoot, true);
        Debug.Log("[MazeLayoutRandomizer] 모든 후보 벽과 상자를 활성화했습니다.", this);
    }

    /// <summary>
    /// 무작위 시드 100회를 시뮬레이션하여 연결성 통과율, 평균 활성 개수, 대칭 쌍 매칭 상태를 검증합니다.
    /// </summary>
    [ContextMenu("Validate 100 Random Seeds")]
    public void Validate100RandomSeeds()
    {
        if (area == null) area = GetComponent<MazeArea>();
        if (area != null) area.SetupReferences();
        RebuildCache();

        bool[] savedWalls = CaptureActiveStates(wallCandidates);
        bool[] savedBoxes = CaptureActiveStates(boxCandidates);

        const int trials = 100;
        int validWallTrials = 0;
        int totalActiveWalls = 0;
        int totalActiveBoxes = 0;

        for (int t = 0; t < trials; t++)
        {
            var rng = new System.Random(DefaultSeedPoolPrime * (t + 1) + DefaultSeedPoolOffset);
            ApplyRandomizedLayout(rng, logFallbackWarning: false);

            int activeWalls = CountActive(wallActiveBuffer);
            if (!validateReachability || IsLayoutReachable(wallActiveBuffer))
            {
                validWallTrials++;
            }
            totalActiveWalls += activeWalls;
            totalActiveBoxes += CountActive(boxActiveBuffer);
        }

        ApplyStates(wallCandidates, savedWalls);
        ApplyStates(boxCandidates, savedBoxes);
        Physics.SyncTransforms();

        int pairedWallUnits = CountPairedUnits(wallUnits);
        int pairedBoxUnits = CountPairedUnits(boxUnits);
        Debug.Log(
            $"[MazeLayoutRandomizer] 100회 검증 완료 — 연결성 통과: {validWallTrials}/{trials}, " +
            $"평균 활성 벽: {totalActiveWalls / (float)trials:F1}/{wallCandidates.Count} (대칭 쌍 {pairedWallUnits}개), " +
            $"평균 활성 상자: {totalActiveBoxes / (float)trials:F1}/{boxCandidates.Count} (대칭 쌍 {pairedBoxUnits}개)",
            this
        );
    }

    private static void SetAllChildrenActive(Transform root, bool active)
    {
        if (root == null) return;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child != null) child.gameObject.SetActive(active);
        }
    }

    private static bool[] CaptureActiveStates(List<GameObject> candidates)
    {
        bool[] states = new bool[candidates.Count];
        for (int i = 0; i < candidates.Count; i++)
        {
            states[i] = candidates[i] != null && candidates[i].activeSelf;
        }
        return states;
    }

    private static int CountActive(bool[] states)
    {
        if (states == null) return 0;
        int count = 0;
        for (int i = 0; i < states.Length; i++)
        {
            if (states[i]) count++;
        }
        return count;
    }

    private static int CountPairedUnits(List<ToggleUnit> units)
    {
        int count = 0;
        for (int i = 0; i < units.Count; i++)
        {
            if (units[i].SecondIndex >= 0) count++;
        }
        return count;
    }

    private void OnDrawGizmosSelected()
    {
        if (!cacheBuilt || area == null) return;

        DrawSymmetricPairGizmos(wallCandidates, wallUnits, new Color(0.2f, 0.9f, 1.0f, 0.7f));
        DrawSymmetricPairGizmos(boxCandidates, boxUnits, new Color(1.0f, 0.85f, 0.2f, 0.7f));

        Gizmos.color = new Color(0.2f, 1.0f, 0.35f, 0.85f);
        for (int i = 0; i < waypointCells.Count; i++)
        {
            int idx = waypointCells[i];
            int gx = idx % gridSize;
            int gz = idx / gridSize;
            Vector2 localXZ = GridIndexToLocalXZ(gx, gz);
            Vector3 worldPos = area.transform.TransformPoint(new Vector3(localXZ.x, 0.25f, localXZ.y));
            Gizmos.DrawWireCube(worldPos, new Vector3(actualCellSize * 0.8f, 0.3f, actualCellSize * 0.8f));
        }
    }

    private static void DrawSymmetricPairGizmos(List<GameObject> candidates, List<ToggleUnit> units, Color color)
    {
        Gizmos.color = color;
        for (int i = 0; i < units.Count; i++)
        {
            ToggleUnit unit = units[i];
            if (unit.SecondIndex < 0) continue;
            if (unit.FirstIndex >= candidates.Count || unit.SecondIndex >= candidates.Count) continue;

            GameObject a = candidates[unit.FirstIndex];
            GameObject b = candidates[unit.SecondIndex];
            if (a == null || b == null) continue;

            Gizmos.DrawLine(a.transform.position + Vector3.up * 0.5f, b.transform.position + Vector3.up * 0.5f);
        }
    }
}
