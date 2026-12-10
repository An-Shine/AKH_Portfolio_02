using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public enum NodeType { Monster = 0, Elite, Store, Shelter, Event, Boss, None }

[System.Serializable]
public class MapNode
{
    public int id;
    public Vector2 layoutOffset;
    public int x, y; 
    public NodeType nodeType = NodeType.None; 
    public bool isActive = false; 
    public bool hasBattlePreset = false;
    public MonsterLevel battleLevel = MonsterLevel.Normal;
    public int minMonsterScore = 0;
    public int maxMonsterScore = 0;

    [System.NonSerialized]
    public List<MapNode> nextNodes = new List<MapNode>(3);
}
public class MapManager : Singleton<MapManager>
{

    [Header("PlayerSettings")]
    public PlayerMove playerMove;

    [Header("Map Settings")]
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int seed;
    private IReadOnlyList<MapNode> mapNodes;
    public IReadOnlyList<MapNode> MapNodes => mapNodes;
    public int Seed => seed;

    [Header("Stage Data")]
    [SerializeField] private NodeTypeData earlyStageData; // 1~9층 확률 데이터
    [SerializeField] private NodeTypeData lateStageData;  // 10~17층 확률 데이터

    private Dictionary<NodeType, NodeTypeDataEntry> earlyRules;
    private Dictionary<NodeType, NodeTypeDataEntry> lateRules;
    
    // 플레이어가 현재 서 있는 위치
    private MapNode currentNode = null;
    private bool isNodeChange = false;
    public MapNode CurrentNode => currentNode;
    private bool hasEncounterPreset;
    private int encounterScore;
    private MonsterLevel encounterLevel = MonsterLevel.Normal;
    private bool canEnchant;
    private bool canRemove;
    public bool CanEnchant => canEnchant;
    public bool CanRemove => canRemove;

    protected override void Awake()
    {
        base.Awake();

        ResolveReferences();
        InitRuleData(); 
        GenerateMap();

        if (playerMove != null)
        {
            playerMove.gameObject.SetActive(false); // 맵이 다 그려지기 전까지 플레이어 숨김
        }
    } 

    private void ResolveReferences()
    {
        if (playerMove == null)
        {
            playerMove = FindFirstObjectByType<PlayerMove>(FindObjectsInactive.Include);
        }
    }
    
    private void InitRuleData()
    {
        earlyRules = earlyStageData != null ? earlyStageData.GetNodeMap() : new Dictionary<NodeType, NodeTypeDataEntry>();
        lateRules = lateStageData != null ? lateStageData.GetNodeMap() : new Dictionary<NodeType, NodeTypeDataEntry>();
    }

    // 생성 결과를 보관하고 같은 seed를 로그에서 재현할 수 있게 남긴다.
    public void GenerateMap()
    {
        if (useRandomSeed) seed = System.Environment.TickCount;
        MapGenerationResult result = MapGenerator.Generate(seed, earlyRules, lateRules);
        mapNodes = result.Nodes;
        currentNode = null;
        Debug.Log($"[MapManager] Seed: {seed}");
        foreach (string warning in result.Warnings)
        {
            Debug.LogWarning($"[MapManager] {warning}");
        }
    }

    // UI 맵 화면에서 노드(버튼)를 클릭했을 때 호출

    public void OnNodeClicked(MapNode targetNode)
    {
        OnNodeClickedAsync(targetNode).Forget();
    }

    private async UniTaskVoid OnNodeClickedAsync(MapNode targetNode)
    {
        if (playerMove == null || MapVisualizer.Instance == null || ButtonEvent.Instance == null) return;
        if (isNodeChange) return;
        if (playerMove.gameObject.activeSelf && playerMove.IsMoving) return;

        // 갈 수 있는 정상적인 길인지 검증
        if (CheckIsPathValid(targetNode))
        {
            isNodeChange = true;

            if (currentNode == null) // 게임 최초 시작 시 (1층 클릭)
            {
                playerMove.gameObject.SetActive(true);
                MapVisualizer.Instance.SetPlayerPositionDirectly(targetNode, new Vector3(0, -100f, 0));
            }

            currentNode = targetNode;

            // 이동 연출(시각 효과) 호출
            await MapVisualizer.Instance.MovePlayerAsync(targetNode);

            if (MapVisualizer.Instance == null || ButtonEvent.Instance == null)
            {
                isNodeChange = false;
                return;
            }

            // 클릭 가능한 버튼 상태 갱신
            MapVisualizer.Instance.UpdateNodeInteractivity(currentNode);

            ButtonEvent.Instance.EnterNode(targetNode);
            isNodeChange = false;
        }
    }


    /// 클릭한 대상 노드가 현재 위치에서 이어져 있는 정상적인 길인지 체크
    private bool CheckIsPathValid(MapNode targetNode)
    {
        if (currentNode == null) return targetNode.y == 0; // 시작 전엔 1층(index 0)만 가능
        return currentNode.nextNodes.Contains(targetNode); // 내 다음 노드 리스트에 있는지 확인
    }

    public void SetEncounterPreset(int score, MonsterLevel level)
    {
        hasEncounterPreset = true;
        encounterScore = score;
        encounterLevel = level;
    }

    public void SetCanEnchant(bool value)
    {
        canEnchant = value;
    }

    public void SetCanRemove(bool value)
    {
        canRemove = value;
    }


    // 데모버전 임시 정예, 보스 스테이지 몬스터 스코어 고정 프리셋 제공 함수
    public bool DemoMonsterScorePreset(out int score, out MonsterLevel level)
    {
        if (!hasEncounterPreset)
        {
            score = 0;
            level = MonsterLevel.Normal;
            return false;
        }

        score = encounterScore;
        level = encounterLevel;
        hasEncounterPreset = false;
        return true;
    }

    public int GetCurrentFloor() => currentNode == null ? 0 : currentNode.y; 
}