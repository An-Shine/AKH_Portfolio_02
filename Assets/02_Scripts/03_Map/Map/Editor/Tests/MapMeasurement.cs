using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEditor;

public class MapMeasurement
{
    public const int Seeds = 10000;
    public static Dictionary<NodeType, NodeTypeDataEntry> LoadRules(bool late)
    {
        string name = late ? "LateStageRule" : "EarlyStageRule";
        return AssetDatabase.LoadAssetAtPath<NodeTypeData>("Assets/06_Data/Stage/" + name + ".asset").GetNodeMap();
    }

    private readonly long[,] _types = new long[20, 7];
    private readonly long[] _nodes = new long[20];
    private int _spacingMaps, _countMaps, _duplicateFloors, _warnings, _fallbacks;
    private readonly long[] _minSpecial = new long[7], _maxSpecial = new long[7];

    public int SpacingViolationMaps => _spacingMaps;
    public int CountViolationMaps => _countMaps;

    // 부모별 최댓값을 합쳐 모든 경로의 위반을 경로 열거 없이 판정한다.
    public void Add(List<MapNode> nodes, bool legacy, int warnings, int fallbacks,
        Dictionary<NodeType, NodeTypeDataEntry> early, Dictionary<NodeType, NodeTypeDataEntry> late)
    {
        var recent = new Dictionary<MapNode, int[]>();
        var counts = new Dictionary<MapNode, int[]>();
        var minimum = new Dictionary<MapNode, int[]>();
        var maximum = new Dictionary<MapNode, int[]>();
        bool spacingBad = false, countBad = false;
        var floorTypes = new int[20, 7];
        foreach (MapNode node in nodes)
        {
            int floor = node.y + 1;
            var r = new int[7];
            var c = new int[7];
            var lo = new int[7];
            var hi = new int[7];
            for (int t = 0; t < 7; t++)
            {
                r[t] = -10;
                lo[t] = int.MaxValue;
            }
            bool parentFound = false;
            foreach (MapNode parent in nodes)
            {
                if (parent.y >= node.y) break;
                if (!parent.nextNodes.Contains(node)) continue;
                parentFound = true;
                for (int t = 0; t < 7; t++)
                {
                    r[t] = Math.Max(r[t], recent[parent][t]);
                    c[t] = Math.Max(c[t], counts[parent][t]);
                    lo[t] = Math.Min(lo[t], minimum[parent][t]);
                    hi[t] = Math.Max(hi[t], maximum[parent][t]);
                }
            }
            if (!parentFound)
            {
                Array.Clear(lo, 0, 7);
            }
            if (!legacy && floor == 10)
            {
                Array.Clear(c, 0, 7);
            }
            Dictionary<NodeType, NodeTypeDataEntry> rules = floor >= (legacy ? 11 : 10) ? late : early;
            int type = (int)node.nodeType;
            if (rules.TryGetValue(node.nodeType, out NodeTypeDataEntry rule))
            {
                if (floor - r[type] <= rule.distanceMin)
                {
                    spacingBad = true;
                }
                if ((legacy || !IsFixedFloor(floor))
                    && rule.maxSpawnCount != -1 && c[type] + 1 > rule.maxSpawnCount)
                {
                    countBad = true;
                }
            }
            r[type] = floor;
            if (legacy || !IsFixedFloor(floor))
            {
                c[type]++;
            }
            if (floor >= (legacy ? 11 : 10) && floor <= (legacy ? 18 : 17) && type > 0 && type < 5)
            {
                lo[type]++;
                hi[type]++;
                lo[5]++;
                hi[5]++;
            }
            recent[node] = r; counts[node] = c; minimum[node] = lo; maximum[node] = hi;
            _types[node.y, type]++; _nodes[node.y]++; floorTypes[node.y, type]++;
            if (node.nodeType == NodeType.Boss)
            {
                for (int t = 1; t <= 5; t++)
                {
                    _minSpecial[t] += lo[t];
                    _maxSpecial[t] += hi[t];
                }
            }
        }
        for (int y = 0; y < 20; y++)
        {
            bool duplicate = false;
            for (int t = 1; t < 5; t++)
            {
                if (floorTypes[y, t] >= 2)
                {
                    duplicate = true;
                }
            }
            if (duplicate)
            {
                _duplicateFloors++;
            }
        }
        if (spacingBad)
        {
            _spacingMaps++;
        }
        if (countBad)
        {
            _countMaps++;
        }
        _warnings += warnings; _fallbacks += fallbacks;
    }

    public string Report(bool legacy)
    {
        var text = new StringBuilder();
        text.AppendLine("| 층 | 평균 노드 수 | Monster % | Elite % | Store % | Shelter % | Event % |");
        text.AppendLine("|---|---:|---:|---:|---:|---:|---:|");
        for (int y = 0; y < (legacy ? 20 : 18); y++)
        {
            text.Append($"| {y + 1} | {_nodes[y] / (double)Seeds:F4}");
            for (int t = 0; t < 5; t++) text.Append($" | {100.0 * _types[y, t] / _nodes[y]:F4}");
            text.AppendLine(" |");
        }
        text.AppendLine($"최소 간격 위반 맵: {_spacingMaps}/{Seeds}, 최대 횟수 위반 맵: {_countMaps}/{Seeds}");
        text.AppendLine($"특수 종류 중복 층/판: {_duplicateFloors / (double)Seeds:F4}, 보정/판: {_warnings / (double)Seeds:F4}, 후보 없음/판: {_fallbacks / (double)Seeds:F4}");
        text.AppendLine("| 후반 특수 종류 | 최소 경로 평균 | 최대 경로 평균 |\n|---|---:|---:|");
        for (int t = 1; t <= 5; t++)
        {
            string label = t == 5 ? "특수 합계" : ((NodeType)t).ToString();
            text.AppendLine($"| {label} | {_minSpecial[t] / (double)Seeds:F4} | {_maxSpecial[t] / (double)Seeds:F4} |");
        }
        return text.ToString();
    }

    private static bool IsFixedFloor(int floor)
    {
        return floor == 1 || floor == 9 || floor == 17 || floor == 18;
    }

    [Test]
    public void LegacyMeasurement10000Seeds()
    {
        Dictionary<NodeType, NodeTypeDataEntry> early = LoadRules(false), late = LoadRules(true);
        var stats = new MapMeasurement();
        for (int seed = 0; seed < Seeds; seed++)
        {
            var map = new LegacyMapGenerator(seed, early, late);
            var nodes = new List<MapNode>();
            foreach (List<MapNode> row in map.MapGrid)
            {
                foreach (MapNode node in row)
                {
                    if (node.isActive)
                    {
                        nodes.Add(node);
                    }
                }
            }
            stats.Add(nodes, true, map.JackpotCount, 0, early, late);
        }
        string report = stats.Report(true);
        File.WriteAllText("Library/MapMeasurementsLegacy.md", report);
        TestContext.WriteLine(report);
    }
}
