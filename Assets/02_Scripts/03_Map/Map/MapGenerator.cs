using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class NodeHistory
{
    private static readonly int s_typeCount = System.Enum.GetValues(typeof(NodeType)).Length;

    public int[] Recent { get; } = new int[s_typeCount];
    public int[] Count { get; } = new int[s_typeCount];

    public NodeHistory()
    {
        for (int i = 0; i < Recent.Length; i++)
        {
            Recent[i] = -10;
        }
    }
}

public sealed class MapGenerationResult
{
    public IReadOnlyList<MapNode> Nodes { get; }
    public int Seed { get; }
    public IReadOnlyList<string> Warnings { get; }

    public MapGenerationResult(List<MapNode> nodes, int seed, List<string> warnings)
    {
        Nodes = nodes.AsReadOnly();
        Seed = seed;
        Warnings = warnings.AsReadOnly();
    }
}

public static class MapGenerator
{
    public const int Width = 7;
    public const int Height = 18;
    public const int PathCount = 6;

    public static MapGenerationResult Generate(int seed,
        Dictionary<NodeType, NodeTypeDataEntry> earlyRules,
        Dictionary<NodeType, NodeTypeDataEntry> lateRules)
    {
        var master = new System.Random(seed);
        var shapeRandom = new System.Random(master.Next());
        var typeRandom = new System.Random(master.Next());
        var layoutRandom = new System.Random(master.Next());
        var grid = new MapNode[Height, Width];
        int firstColumn = shapeRandom.Next(Width);
        for (int path = 0; path < PathCount; path++)
        {
            int x = path == 0 ? firstColumn : shapeRandom.Next(path == 1 ? Width - 1 : Width);
            if (path == 1 && x >= firstColumn)
            {
                x++;
            }
            for (int y = 0; y < Height - 2; y++)
            {
                MapNode node = GetOrCreate(grid, x, y);
                var candidates = new List<int>(3);
                for (int nextX = Math.Max(0, x - 1); nextX <= Math.Min(Width - 1, x + 1); nextX++)
                {
                    MapNode opposite = grid[y, nextX];
                    MapNode target = grid[y + 1, x];
                    if (nextX != x && opposite != null && target != null && opposite.nextNodes.Contains(target)) continue;
                    candidates.Add(nextX);
                }
                int chosen = candidates[shapeRandom.Next(candidates.Count)];
                MapNode child = GetOrCreate(grid, chosen, y + 1);
                if (!node.nextNodes.Contains(child))
                {
                    node.nextNodes.Add(child);
                }
                x = chosen;
            }
        }
        MapNode boss = GetOrCreate(grid, (Width - 1) / 2, Height - 1);
        var nodes = new List<MapNode>();
        var parents = new Dictionary<MapNode, List<MapNode>>();
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                MapNode node = grid[y, x];
                if (node == null) continue;
                node.id = nodes.Count;
                nodes.Add(node);
                parents[node] = new List<MapNode>();
                if (y == Height - 2)
                {
                    node.nextNodes.Add(boss);
                }
            }
        }
        foreach (MapNode node in nodes)
        {
            node.nextNodes.Sort((left, right) => left.x.CompareTo(right.x));
            foreach (MapNode child in node.nextNodes)
            {
                parents[child].Add(node);
            }
        }
        var histories = new Dictionary<MapNode, NodeHistory>();
        var warnings = new List<string>();
        for (int y = 0; y < Height; y++)
        {
            var row = new List<MapNode>();
            for (int x = 0; x < Width; x++)
            {
                MapNode node = grid[y, x];
                if (node == null) continue;
                int floor = y + 1;
                NodeHistory history = MergeHistory(parents[node], histories, floor);
                NodeType fixedType = FixedType(floor);
                node.nodeType = fixedType != NodeType.None ? fixedType : SelectType(node, floor, history,
                    parents[node], floor >= 10 ? lateRules : earlyRules, typeRandom, warnings);
                Record(history, node.nodeType, floor, fixedType == NodeType.None);
                histories[node] = history;
                row.Add(node);
            }
            if (FixedType(y + 1) == NodeType.None && row.Count >= 3 && row[0].nodeType != NodeType.Monster
                && row.TrueForAll(node => node.nodeType == row[0].nodeType))
            {
                MapNode changed = row[typeRandom.Next(row.Count)];
                changed.nodeType = NodeType.Monster;
                NodeHistory history = MergeHistory(parents[changed], histories, y + 1);
                Record(history, NodeType.Monster, y + 1, true);
                histories[changed] = history;
                warnings.Add($"중복 보정: {y + 1}층 노드 {changed.id}");
            }
        }
        foreach (MapNode node in nodes)
        {
            node.layoutOffset = node == boss ? Vector2.zero : new Vector2(
                (float)(layoutRandom.NextDouble() * 2 - 1), (float)(layoutRandom.NextDouble() * 2 - 1));
        }
        return new MapGenerationResult(nodes, seed, warnings);
    }

    public static NodeType FixedType(int floor)
    {
        if (floor == 1) return NodeType.Monster;
        if (floor == 9 || floor == 17) return NodeType.Shelter;
        if (floor == 18) return NodeType.Boss;
        return NodeType.None;
    }

    private static MapNode GetOrCreate(MapNode[,] grid, int x, int y)
    {
        if (grid[y, x] == null)
        {
            grid[y, x] = new MapNode { x = x, y = y, isActive = true };
        }
        return grid[y, x];
    }

    private static NodeHistory MergeHistory(List<MapNode> parents, Dictionary<MapNode, NodeHistory> histories, int floor)
    {
        var merged = new NodeHistory();
        foreach (MapNode parent in parents)
        {
            NodeHistory history = histories[parent];
            for (int t = 0; t < merged.Recent.Length; t++)
            {
                merged.Recent[t] = Math.Max(merged.Recent[t], history.Recent[t]);
                merged.Count[t] = Math.Max(merged.Count[t], history.Count[t]);
            }
        }
        if (floor == 10)
        {
            Array.Clear(merged.Count, 0, merged.Count.Length);
        }
        return merged;
    }

    private static void Record(NodeHistory history, NodeType type, int floor, bool random)
    {
        history.Recent[(int)type] = floor;
        if (random)
        {
            history.Count[(int)type]++;
        }
    }

    private static NodeType SelectType(MapNode node, int floor, NodeHistory history, List<MapNode> parents,
        Dictionary<NodeType, NodeTypeDataEntry> rules, System.Random random, List<string> warnings)
    {
        var candidates = new List<NodeType>();
        var weights = new List<double>();
        double total = 0;
        for (int t = 0; t < (int)NodeType.Boss; t++)
        {
            NodeType type = (NodeType)t;
            if (!rules.TryGetValue(type, out NodeTypeDataEntry rule)) continue;
            if (rule.maxSpawnCount != -1 && history.Count[t] >= rule.maxSpawnCount) continue;
            if (floor < rule.minSpawnStep || floor - history.Recent[t] <= rule.distanceMin) continue;
            bool excluded = false;
            for (int future = floor + 1; future <= Height; future++)
            {
                if (FixedType(future) == type && future - floor <= rule.distanceMin)
                {
                    excluded = true;
                }
            }
            if (type != NodeType.Monster)
            {
                foreach (MapNode parent in parents)
                {
                    foreach (MapNode sibling in parent.nextNodes)
                    {
                        if (sibling != node && sibling.nodeType == type)
                        {
                            excluded = true;
                        }
                    }
                }
            }
            if (excluded) continue;
            int reference = Math.Max(0, history.Recent[t]);
            if (floor >= 10)
            {
                reference = Math.Max(reference, 9);
            }
            int over = floor - reference - rule.distanceMax + 1;
            double weight = rule.ratio * (rule.distanceMax > 0 && over >= 1 ? Math.Pow(2, over) : 1);
            if (weight <= 0) continue;
            candidates.Add(type);
            weights.Add(weight);
            total += weight;
        }
        if (candidates.Count == 0)
        {
            warnings.Add($"후보 없음: {floor}층 노드 {node.id}");
            return NodeType.Monster;
        }
        double value = random.NextDouble() * total;
        for (int i = 0; i < candidates.Count; i++)
        {
            value -= weights[i];
            if (value < 0) return candidates[i];
        }
        return candidates[candidates.Count - 1];
    }
}
