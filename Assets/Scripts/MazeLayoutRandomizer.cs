using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 미로 환경(MazeArea)의 후보 벽(RandomWalls) 및 후보 상자(RandomBoxes)를
/// 에피소드마다 지정된 비율(기본 50%)만큼 무작위로 활성화/비활성화하는 컴포넌트입니다.
/// </summary>
public class MazeLayoutRandomizer : MonoBehaviour
{
    [Header("랜덤 그룹 컨테이너")]
    [Tooltip("에피소드마다 무작위로 On/Off할 후보 벽 루트 (미지정 시 RandomWalls 자동 탐색)")]
    public Transform randomWallsRoot;

    [Tooltip("에피소드마다 무작위로 On/Off할 후보 상자 루트 (미지정 시 RandomBoxes 자동 탐색)")]
    public Transform randomBoxesRoot;

    [Header("활성화 설정")]
    [Tooltip("후보 벽의 무작위 활성화/비활성화 적용 여부")]
    public bool randomizeWalls = true;

    [Tooltip("후보 상자의 무작위 활성화/비활성화 적용 여부")]
    public bool randomizeBoxes = true;

    [Tooltip("에피소드마다 전체 후보 벽/상자 중 활성화할 비율 (0.5 = 정확히 절반)")]
    [Range(0f, 1f)]
    public float activeRatio = 0.5f;

    private MazeArea area;
    private readonly List<GameObject> wallCandidates = new List<GameObject>();
    private readonly List<GameObject> boxCandidates = new List<GameObject>();
    private int[] shuffleOrderBuffer;
    private bool cacheBuilt;

    private void Awake()
    {
        if (area == null) area = GetComponent<MazeArea>();
    }

    /// <summary>
    /// 소속 MazeArea를 연결하고 후보 벽/상자 목록 캐시를 구축합니다.
    /// </summary>
    public void Initialize(MazeArea mazeArea)
    {
        area = mazeArea != null ? mazeArea : GetComponent<MazeArea>();
        RebuildCache();
    }

    /// <summary>
    /// RandomWalls 및 RandomBoxes 직계 자식 후보 목록과 셔플 버퍼를 다시 구축합니다.
    /// </summary>
    public void RebuildCache()
    {
        if (area == null) area = GetComponent<MazeArea>();
        if (area == null) return;

        ResolveRandomRoots();
        CollectDirectChildren(randomWallsRoot, wallCandidates);
        CollectDirectChildren(randomBoxesRoot, boxCandidates);

        int maxCandidates = Mathf.Max(wallCandidates.Count, boxCandidates.Count);
        if (shuffleOrderBuffer == null || shuffleOrderBuffer.Length < maxCandidates)
        {
            shuffleOrderBuffer = new int[maxCandidates];
        }

        cacheBuilt = true;
    }

    /// <summary>
    /// 에피소드 시작/리셋 시 전체 후보 벽과 후보 상자 각각에서 설정 비율(기본 절반)만 무작위로 활성화합니다.
    /// </summary>
    public void ApplyForNextEpisode()
    {
        if (!cacheBuilt) RebuildCache();
        if (area == null) return;

        if (randomizeWalls) ActivateRandomSubset(wallCandidates);
        if (randomizeBoxes) ActivateRandomSubset(boxCandidates);

        Physics.SyncTransforms();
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

    private void ActivateRandomSubset(List<GameObject> candidates)
    {
        int count = candidates.Count;
        if (count == 0) return;

        int targetCount = Mathf.Clamp(Mathf.RoundToInt(count * Mathf.Clamp01(activeRatio)), 0, count);

        for (int i = 0; i < count; i++)
        {
            shuffleOrderBuffer[i] = i;
        }

        for (int i = count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            int tmp = shuffleOrderBuffer[i];
            shuffleOrderBuffer[i] = shuffleOrderBuffer[swapIndex];
            shuffleOrderBuffer[swapIndex] = tmp;
        }

        for (int i = 0; i < count; i++)
        {
            GameObject go = candidates[shuffleOrderBuffer[i]];
            if (go == null) continue;

            bool shouldBeActive = i < targetCount;
            if (go.activeSelf != shouldBeActive)
            {
                go.SetActive(shouldBeActive);
            }
        }
    }

    // ───────────────────────────── 에디터 미리보기 도구 ─────────────────────────────

    /// <summary>
    /// 현재 씬에서 50% 무작위 배치를 즉시 1회 미리보기합니다.
    /// </summary>
    [ContextMenu("Preview Random Layout")]
    public void PreviewRandomLayout()
    {
        if (area == null) area = GetComponent<MazeArea>();
        if (area != null) area.SetupReferences();
        RebuildCache();

        if (randomizeWalls) ActivateRandomSubset(wallCandidates);
        if (randomizeBoxes) ActivateRandomSubset(boxCandidates);
        Physics.SyncTransforms();

        Debug.Log(
            $"[MazeLayoutRandomizer] 미리보기 적용 — 활성 벽 {CountActive(wallCandidates)}/{wallCandidates.Count}, " +
            $"활성 상자 {CountActive(boxCandidates)}/{boxCandidates.Count}",
            this
        );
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

    private static void SetAllChildrenActive(Transform root, bool active)
    {
        if (root == null) return;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child != null) child.gameObject.SetActive(active);
        }
    }

    private static int CountActive(List<GameObject> candidates)
    {
        int count = 0;
        for (int i = 0; i < candidates.Count; i++)
        {
            if (candidates[i] != null && candidates[i].activeSelf) count++;
        }
        return count;
    }
}
