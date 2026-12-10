using System.Collections.Generic;

public class LegacyBranch
{
    // Dictionary에서 Enum을 인덱스로 쓰는 배열 캐싱
    private readonly NodeTypeDataEntry[] _fastRules;

    private int[] _lastSeenStep; // 특정 타입이 마지막으로 등장한 층 기록
    private int[] _spawnCount;   // 특정 타입이 지금까지 몇 번 등장했는지 기록
    private int _typeCount;      // 전체 노드 타입의 개수

    public LegacyBranch(Dictionary<NodeType, NodeTypeDataEntry> rules)
    {
        _typeCount = System.Enum.GetValues(typeof(NodeType)).Length;
        _fastRules = new NodeTypeDataEntry[_typeCount];

        foreach (KeyValuePair<NodeType, NodeTypeDataEntry> kvp in rules)
        {
            _fastRules[(int)kvp.Key] = kvp.Value;
        }

        _lastSeenStep = new int[_typeCount];
        _spawnCount = new int[_typeCount];

        ResetState();
    }

    private void ResetState()
    {
        for (int i = 0; i < _typeCount; i++)
        {
            _lastSeenStep[i] = -10; // 초기값을 음수로 주어 첫 등장 시 쿨타임에 걸리지 않게 함
            _spawnCount[i] = 0;
        }
    }

    // 후반부 확률로 교체할때 전반부 기록 이어받는용 함수
    public void InheritData(LegacyBranch oldLegacyBranch)
    {
        System.Array.Copy(oldLegacyBranch._lastSeenStep, _lastSeenStep, _typeCount);
        System.Array.Copy(oldLegacyBranch._spawnCount, _spawnCount, _typeCount);
    }

    /// 현재 층에서 등장할 수 있는 조건 검사
    public bool CanSpawn(NodeType type, int currentFloor)
    {
        int idx = (int)type;
        NodeTypeDataEntry rule = _fastRules[idx];

        if (rule == null) return false;

        if (rule.maxSpawnCount != -1 && _spawnCount[idx] >= rule.maxSpawnCount) return false; // 최대 등장 횟수 초과
        if (currentFloor < rule.minSpawnStep) return false; // 아직 나올 수 있는 층이 아님
        if (currentFloor - _lastSeenStep[idx] <= rule.distanceMin) return false; // 연속 등장 방지

        return true;
    }

    // 천장 시스템 검사
    public bool CheckPity(NodeType type, int currentFloor)
    {
        int idx = (int)type;
        NodeTypeDataEntry rule = _fastRules[idx];

        if (rule == null) return false;
        if (rule.maxSpawnCount != -1 && _spawnCount[idx] >= rule.maxSpawnCount) return false;
        if (currentFloor < rule.minSpawnStep) return false;
        if (rule.distanceMax <= 0) return false; // 천장 설정이 없으면 패스

        int lastSeen = (_lastSeenStep[idx] < 0) ? 0 : _lastSeenStep[idx];
        return (currentFloor - lastSeen >= rule.distanceMax); // 천장 도달 여부
    }

    public void OnNodeSelected(NodeType type, int currentFloor)
    {
        int idx = (int)type;
        _lastSeenStep[idx] = currentFloor;
        _spawnCount[idx]++;
    }

    /// 가로줄 잭팟(상점 3개 등)이 터져서 노드를 강제로 바꿨을 때, 과거 기록을 롤백하는 함수

    public void ModifyHistory(NodeType oldType, NodeType newType, int currentFloor)
    {
        int oldIdx = (int)oldType;
        if (_spawnCount[oldIdx] > 0)
        {
            _spawnCount[oldIdx]--; // 취소된 타입의 카운트 원상복구
        }
        OnNodeSelected(newType, currentFloor);
    }
}

public class LegacyMapGenerator
{


    private int _width = 3, _height = 20;
    public List<List<MapNode>> MapGrid;
    private List<LegacyBranch> _branches;
    private Dictionary<NodeType, NodeTypeDataEntry> _earlyRules, _lateRules;
    private readonly List<NodeType> _cachedPityList = new List<NodeType>();
    private System.Random _random;
    public int JackpotCount { get; private set; }
    public LegacyMapGenerator(int seed, Dictionary<NodeType, NodeTypeDataEntry> early, Dictionary<NodeType, NodeTypeDataEntry> late)
    {
        _random = new System.Random(seed);
        _earlyRules = early;
        _lateRules = late;
        InitBranches();
        GenerateMap();
    }
    private void InitBranches()
    {
        _branches = new List<LegacyBranch>(_width);
        for (int i = 0; i < _width; i++)
        {
            _branches.Add(new LegacyBranch(_earlyRules)); // 초기에는 전반부 룰 세팅
        }
    }

    // 맵 결정 메인로직
    public void GenerateMap()
    {
        // 1. 빈 맵 그리드 생성
        MapGrid = new List<List<MapNode>>(_height);
        for (int y = 0; y < _height; y++)
        {
            List<MapNode> row = new List<MapNode>(_width);
            for (int x = 0; x < _width; x++) row.Add(new MapNode { x = x, y = y });
            MapGrid.Add(row);
        }



        // 2. 층별 노드 타입 결정 (규칙 기반 랜덤 생성)
        List<NodeType> floorTypes = new List<NodeType>(_width);
        Dictionary<NodeType, NodeTypeDataEntry> currentRules = _earlyRules;

        for (int floor = 1; floor <= _height; floor++)
        {
             int floorIndex = floor - 1;

            if (floor == 11)
            {
                currentRules = _lateRules;
                List<LegacyBranch> oldLegacyBranches = new List<LegacyBranch>(_branches);
                _branches.Clear();

                for (int i = 0; i < _width; i++)
                {
                    LegacyBranch newLegacyBranch = new LegacyBranch(_lateRules);
                    newLegacyBranch.InheritData(oldLegacyBranches[i]);
                    _branches.Add(newLegacyBranch);
                }
            }

            floorTypes.Clear();

            bool isSingleNodeFloor = (floor == 10 || floor == 19 || floor == 20);
            int center = _width / 2;

            for (int x = 0; x < _width; x++)
            {
                MapNode node = MapGrid[floorIndex][x];

                if (isSingleNodeFloor && x != center)
                {
                    node.nodeType = NodeType.None;
                    node.isActive = false;
                    continue;
                }

                NodeType selectedType = DetermineNodeType(_branches[x], floor, currentRules);

                node.nodeType = selectedType;
                node.isActive = true;

                floorTypes.Add(selectedType);
                _branches[x].OnNodeSelected(selectedType, floor);
            }

            if (!isSingleNodeFloor)
            {
                CheckAndFixJackpot(floorIndex, floor, floorTypes);
            }
        }

        // 3. 결정된 노드들을 연결하는 선 긋기
        GenerateFixedPaths();
    }
    // 노드 타입 결정 로직
    private NodeType DetermineNodeType(LegacyBranch branch, int floor, Dictionary<NodeType, NodeTypeDataEntry> rules)
    {
        if (floor == 1) return NodeType.Monster;
        if (floor == 10) return NodeType.Shelter;
        if (floor == 19) return NodeType.Shelter;
        if (floor == 20) return NodeType.Boss;


        _cachedPityList.Clear();
        foreach (NodeType key in rules.Keys)
        {
            if (branch.CheckPity(key, floor))
            {
                _cachedPityList.Add(key);
            }
        }

        // 천장에 도달한 방이 있다면 그 중 하나를 무조건 출현
        if (_cachedPityList.Count > 0) return _cachedPityList[_random.Next(_cachedPityList.Count)];

        // 랜덤 뽑기
        float totalWeight = 0f;
        foreach (NodeTypeDataEntry entry in rules.Values)
        {
            if (branch.CanSpawn(entry.type, floor))
            {
                totalWeight += entry.ratio;
            }
        }

        if (totalWeight <= 0) return NodeType.Monster; // 나올 게 없으면 몬스터로 기본 고정

        float randomValue = (float)(_random.NextDouble() * totalWeight);
        foreach (NodeTypeDataEntry entry in rules.Values)
        {
            if (branch.CanSpawn(entry.type, floor))
            {
                randomValue -= entry.ratio;
                if (randomValue <= 0) return entry.type;
            }
        }

        return NodeType.Monster;
    }

    // 잭팟시 기본 몬스터로 1개 강제변경
    private void CheckAndFixJackpot(int floorIndex, int currentFloor, List<NodeType> types)
    {
        if (types.Count >= 3)
        {
            NodeType first = types[0];
            if (first != NodeType.Monster) // 몬스터 3마리는 정상
            {
                bool allSame = true;
                for(int i = 1; i < types.Count; i++)
                {
                    if (types[i] != first)
                    {
                        allSame = false;
                        break;
                    }
                }

                if (allSame) // 전부 똑같다면
                {
                    JackpotCount++;
                    int targetIdx = _random.Next(_width);
                    MapGrid[floorIndex][targetIdx].nodeType = NodeType.Monster;
                    _branches[targetIdx].ModifyHistory(first, NodeType.Monster, currentFloor); // 롤백
                }
            }
        }
    }


    // 층별 형태에 맞춰 노드연결 설정

    private void GenerateFixedPaths()
    {
        foreach (List<MapNode> row in MapGrid)
        {
            foreach (MapNode node in row)
            {
                node.nextNodes.Clear();
            }
        }

        for (int y = 0; y < _height - 1; y++)
        {
            List<int> nextActiveXs = new List<int>(_width);
            for (int nextX = 0; nextX < _width; nextX++)
            {
                if (MapGrid[y + 1][nextX].isActive)
                {
                    nextActiveXs.Add(nextX);
                }
            }

            int currentActiveCount = 0;
            for (int x = 0; x < _width; x++)
            {
                if (MapGrid[y][x].isActive)
                {
                    currentActiveCount++;
                }
            }

            for (int x = 0; x < _width; x++)
            {
                MapNode currentNode = MapGrid[y][x];
                if (!currentNode.isActive) continue;

                // 다음 층 활성 노드가 1개면 수렴
                if (nextActiveXs.Count == 1)
                {
                    TryConnect(currentNode, nextActiveXs[0], y + 1);
                }
                // 현재 층이 1개(휴식방 등)이고 다음 층이 여러 개면 모든 갈래로 퍼짐
                else if (currentActiveCount == 1)
                {
                    foreach (int nextX in nextActiveXs) TryConnect(currentNode, nextX, y + 1);
                }
                // 그 외에는 같은 열로 직진
                else
                {
                    TryConnect(currentNode, x, y + 1);
                }
            }
        }
    }

    private void TryConnect(MapNode fromNode, int targetX, int targetY)
    {
        if (targetY >= _height || targetX < 0 || targetX >= _width) return;

        MapNode targetNode = MapGrid[targetY][targetX];
        if (!targetNode.isActive) return;

        fromNode.nextNodes.Add(targetNode); // 다음 갈 수 있는 방으로 등록
    }


}
