using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

public class MapGeneratorTests
{
    private MapMeasurement _stats;
    private int _crossings, _connections, _fixedTypes, _siblings, _determinism;

    [OneTimeSetUp]
    public void Measure10000Seeds()
    {
        Dictionary<NodeType, NodeTypeDataEntry> early = MapMeasurement.LoadRules(false);
        Dictionary<NodeType, NodeTypeDataEntry> late = MapMeasurement.LoadRules(true);
        _stats = new MapMeasurement();
        for (int seed = 0; seed < MapMeasurement.Seeds; seed++)
        {
            MapGenerationResult map = MapGenerator.Generate(seed, early, late);
            MapGenerationResult repeat = MapGenerator.Generate(seed, early, late);
            var nodes = new List<MapNode>(map.Nodes);
            var parents = new Dictionary<MapNode, List<MapNode>>();
            foreach (MapNode node in nodes)
            {
                parents[node] = new List<MapNode>();
            }
            int bosses = 0;
            foreach (MapNode node in nodes)
            {
                MapNode other = repeat.Nodes[node.id];
                if (node.id != nodes.IndexOf(node) || node.id != other.id || node.x != other.x || node.y != other.y
                    || node.nodeType != other.nodeType || !node.layoutOffset.x.Equals(other.layoutOffset.x)
                    || !node.layoutOffset.y.Equals(other.layoutOffset.y)
                    || node.nextNodes.Count != other.nextNodes.Count)
                {
                    _determinism++;
                }
                for (int i = 0; i < node.nextNodes.Count; i++)
                {
                    if (node.nextNodes[i].id != other.nextNodes[i].id)
                    {
                        _determinism++;
                    }
                }
                if (node.nodeType == NodeType.Boss)
                {
                    bosses++;
                    if (node.x != 3 || node.y != 17 || node.id != nodes.Count - 1 || node.nextNodes.Count != 0)
                    {
                        _connections++;
                    }
                }
                else if (node.nextNodes.Count == 0)
                {
                    _connections++;
                }
                if (!node.isActive)
                {
                    _connections++;
                }
                NodeType fixedType = node.y == 0 ? NodeType.Monster
                    : node.y == 8 || node.y == 16 ? NodeType.Shelter
                    : node.y == 17 ? NodeType.Boss : NodeType.None;
                if (fixedType != NodeType.None && node.nodeType != fixedType)
                {
                    _fixedTypes++;
                }
                foreach (MapNode child in node.nextNodes)
                {
                    parents[child].Add(node);
                    if (child.y != node.y + 1)
                    {
                        _connections++;
                    }
                    foreach (MapNode adjacent in nodes)
                    {
                        if (adjacent.y != node.y || adjacent.x != child.x || adjacent.x == node.x) continue;
                        foreach (MapNode opposite in adjacent.nextNodes)
                        {
                            if (opposite.x == node.x && opposite.y == child.y)
                            {
                                _crossings++;
                            }
                        }
                    }
                }
                if (fixedType == NodeType.None)
                {
                    foreach (MapNode parent in nodes)
                    {
                        if (!parent.nextNodes.Contains(node)) continue;
                        foreach (MapNode sibling in parent.nextNodes)
                        {
                            if (sibling != node && node.nodeType != NodeType.Monster && sibling.nodeType == node.nodeType)
                            {
                                _siblings++;
                            }
                        }
                    }
                }
            }
            if (bosses != 1)
            {
                _connections++;
            }
            foreach (MapNode node in nodes)
            {
                if (node.y > 0 && parents[node].Count == 0)
                {
                    _connections++;
                }
            }
            int corrections = 0, fallbacks = 0;
            foreach (string warning in map.Warnings)
            {
                if (warning.StartsWith("후보 없음"))
                {
                    fallbacks++;
                }
                else
                {
                    corrections++;
                }
            }
            _stats.Add(nodes, false, corrections, fallbacks, early, late);
        }
        File.WriteAllText("Library/MapMeasurementsNew.md", _stats.Report(false));
    }

    [Test]
    public void NoCrossingEdges()
    {
        Assert.That(_crossings, Is.Zero);
    }
    [Test]
    public void ConnectedNodesAndSingleBoss()
    {
        Assert.That(_connections, Is.Zero);
    }
    [Test]
    public void FixedFloorTypes()
    {
        Assert.That(_fixedTypes, Is.Zero);
    }
    [Test]
    public void MinimumSpacingOnEveryPath()
    {
        Assert.That(_stats.SpacingViolationMaps, Is.Zero);
    }
    [Test]
    public void RandomSpawnLimitPerSegment()
    {
        Assert.That(_stats.CountViolationMaps, Is.Zero);
    }
    [Test]
    public void NoRandomSpecialSiblings()
    {
        Assert.That(_siblings, Is.Zero);
    }
    [Test]
    public void SameSeedIsIdentical()
    {
        Assert.That(_determinism, Is.Zero);
    }
    [Test]
    public void PrintMeasurements()
    {
        TestContext.WriteLine(_stats.Report(false));
    }
}
