using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using HierarchyKit;
using HierarchyKit.Abstractions;
using HierarchyKit.Operations;
using HierarchyKit.Search;
using System.Reflection;

BenchmarkSwitcher.FromAssembly(typeof(HierarchyMutationBenchmarks).Assembly).Run(args);

[MemoryDiagnoser]
public class HierarchyMutationBenchmarks
{
    private const int SourceParentId = 1;
    private const int TargetParentId = 2;
    private const int SubtreeRootId = 3;
    private const int MoveRepetitions = 32;

    private Hierarchy<int, BenchmarkNode> _hierarchy = null!;

    [Params(100, 1_000, 5_000, 10_000, 100_000)]
    public int NodeCount { get; set; }

    [IterationSetup(Target = nameof(Add))]
    public void SetupAdd() => _hierarchy = BenchmarkHierarchyFactory.CreateWide(NodeCount);

    [IterationSetup(Target = nameof(MoveLeaf))]
    public void SetupMoveLeaf() => _hierarchy = BenchmarkHierarchyFactory.CreateWide(NodeCount);

    [IterationSetup(Target = nameof(MoveSubtree))]
    public void SetupMoveSubtree() => _hierarchy = BenchmarkHierarchyFactory.CreateMoveSubtree(NodeCount);

    [IterationSetup(Target = nameof(RemoveLeafCascade))]
    public void SetupRemoveLeafCascade() => _hierarchy = BenchmarkHierarchyFactory.CreateWide(NodeCount);

    [IterationSetup(Target = nameof(RemoveSmallSubtreeCascade))]
    public void SetupRemoveSmallSubtreeCascade() => _hierarchy = BenchmarkHierarchyFactory.CreateSmallSubtree(NodeCount);

    [IterationSetup(Target = nameof(RemoveLargeSubtreeCascade))]
    public void SetupRemoveLargeSubtreeCascade() => _hierarchy = BenchmarkHierarchyFactory.CreateLargeSubtree(NodeCount);

    [IterationSetup(Target = nameof(RemovePromoteChildren))]
    public void SetupRemovePromoteChildren() => _hierarchy = BenchmarkHierarchyFactory.CreatePromoteChildren(NodeCount);

    [IterationSetup(Target = nameof(RepeatedMoves))]
    public void SetupRepeatedMoves() => _hierarchy = BenchmarkHierarchyFactory.CreateWide(NodeCount);

    [Benchmark]
    public int Add()
    {
        _hierarchy.Add(new BenchmarkNode(NodeCount), TargetParentId);
        return _hierarchy.Count;
    }

    [Benchmark]
    public int MoveLeaf()
    {
        _hierarchy.Move(NodeCount - 1, TargetParentId);
        return _hierarchy.Count;
    }

    [Benchmark]
    public int MoveSubtree()
    {
        _hierarchy.Move(SubtreeRootId, TargetParentId);
        return _hierarchy.Count;
    }

    [Benchmark]
    public int RemoveLeafCascade()
    {
        _hierarchy.Remove(NodeCount - 1, RemoveBehavior.Cascade);
        return _hierarchy.Count;
    }

    [Benchmark]
    public int RemoveSmallSubtreeCascade()
    {
        _hierarchy.Remove(SubtreeRootId, RemoveBehavior.Cascade);
        return _hierarchy.Count;
    }

    [Benchmark]
    public int RemoveLargeSubtreeCascade()
    {
        _hierarchy.Remove(SubtreeRootId, RemoveBehavior.Cascade);
        return _hierarchy.Count;
    }

    [Benchmark]
    public int RemovePromoteChildren()
    {
        _hierarchy.Remove(SubtreeRootId, RemoveBehavior.PromoteChildren);
        return _hierarchy.Count;
    }

    [Benchmark(OperationsPerInvoke = MoveRepetitions)]
    public int RepeatedMoves()
    {
        for (var moveIndex = 0; moveIndex < MoveRepetitions; moveIndex++)
        {
            var parentId = moveIndex % 2 == 0 ? TargetParentId : SourceParentId;
            _hierarchy.Move(NodeCount - 1, parentId);
        }

        return _hierarchy.Count;
    }
}

[MemoryDiagnoser]
public class HierarchyTraversalBenchmarks
{
    private const int RootId = 0;

    private Hierarchy<int, BenchmarkNode> _hierarchy = null!;
    private SearchOptions _maxDepthOptions = null!;

    [Params(100, 1_000, 5_000, 10_000, 100_000)]
    public int NodeCount { get; set; }

    [Params(TreeShape.Deep, TreeShape.Wide)]
    public TreeShape Shape { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _hierarchy = Shape == TreeShape.Deep
            ? BenchmarkHierarchyFactory.CreateDeep(NodeCount)
            : BenchmarkHierarchyFactory.CreateWideFromRoot(NodeCount);

        _maxDepthOptions = new SearchOptions
        {
            Traversal = new TraversalOptions { MaxDepth = 4 }
        };
    }

    [Benchmark]
    public int GetRootChildren() => _hierarchy.GetChildren(RootId).Count;

    [Benchmark]
    public int TraverseFullSubtree() => _hierarchy.Descendants(RootId).Count();

    [Benchmark]
    public int TraverseWithMaxDepth() => _hierarchy.Descendants(RootId, _maxDepthOptions).Count();
}

public enum TreeShape
{
    Deep,
    Wide
}

internal static class BenchmarkHierarchyFactory
{
    private const int RootId = 0;
    private const int SourceParentId = 1;
    private const int TargetParentId = 2;
    private const int SubtreeRootId = 3;

    private static readonly FieldInfo NodesField = GetField(typeof(Hierarchy<int, BenchmarkNode>), "_nodes");
    private static readonly FieldInfo RelationsField = GetField(typeof(Hierarchy<int, BenchmarkNode>), "_relations");
    private static readonly Type RelationsType = typeof(Hierarchy<int, BenchmarkNode>).Assembly
        .GetType("HierarchyKit.Hierarchy.TreeRelations`1", throwOnError: true)!
        .MakeGenericType(typeof(int));
    private static readonly FieldInfo ParentsField = GetField(RelationsType, "_parents");
    private static readonly FieldInfo ChildrenField = GetField(RelationsType, "_children");

    public static Hierarchy<int, BenchmarkNode> CreateWide(int nodeCount)
    {
        return CreateSeeded(nodeCount, GetMutationParentId);
    }

    public static Hierarchy<int, BenchmarkNode> CreateWideFromRoot(int nodeCount)
    {
        return CreateSeeded(nodeCount, id => id == RootId ? null : RootId);
    }

    public static Hierarchy<int, BenchmarkNode> CreateDeep(int nodeCount)
    {
        return CreateSeeded(nodeCount, id => id == RootId ? null : id - 1);
    }

    public static Hierarchy<int, BenchmarkNode> CreateMoveSubtree(int nodeCount)
    {
        return CreateSeeded(nodeCount, GetMoveSubtreeParentId);
    }

    public static Hierarchy<int, BenchmarkNode> CreateSmallSubtree(int nodeCount)
    {
        var subtreeEnd = Math.Min(nodeCount, 14);
        return CreateSeeded(nodeCount, id => GetSmallSubtreeParentId(id, subtreeEnd));
    }

    public static Hierarchy<int, BenchmarkNode> CreateLargeSubtree(int nodeCount)
    {
        var subtreeStart = nodeCount / 2;
        return CreateSeeded(nodeCount, id => GetLargeSubtreeParentId(id, subtreeStart));
    }

    public static Hierarchy<int, BenchmarkNode> CreatePromoteChildren(int nodeCount)
    {
        return CreateSeeded(nodeCount, GetMoveSubtreeParentId);
    }

    private static int? GetMutationParentId(int id)
    {
        if (id == RootId)
        {
            return null;
        }

        return id <= TargetParentId ? RootId : SourceParentId;
    }

    private static int? GetMoveSubtreeParentId(int id)
    {
        if (id == RootId)
        {
            return null;
        }

        if (id <= TargetParentId)
        {
            return RootId;
        }

        return id == SubtreeRootId ? SourceParentId : SubtreeRootId;
    }

    private static int? GetSmallSubtreeParentId(int id, int subtreeEnd)
    {
        if (id == RootId)
        {
            return null;
        }

        if (id <= TargetParentId)
        {
            return RootId;
        }

        if (id == SubtreeRootId)
        {
            return SourceParentId;
        }

        return id < subtreeEnd ? SubtreeRootId : SourceParentId;
    }

    private static int? GetLargeSubtreeParentId(int id, int subtreeStart)
    {
        if (id == RootId)
        {
            return null;
        }

        if (id <= TargetParentId)
        {
            return RootId;
        }

        if (id == SubtreeRootId || id < subtreeStart)
        {
            return SourceParentId;
        }

        return SubtreeRootId;
    }

    private static Hierarchy<int, BenchmarkNode> CreateSeeded(int nodeCount, Func<int, int?> getParentId)
    {
        var hierarchy = new Hierarchy<int, BenchmarkNode>();
        var nodes = (Dictionary<int, BenchmarkNode>)NodesField.GetValue(hierarchy)!;
        var relations = RelationsField.GetValue(hierarchy)!;
        var parents = (Dictionary<int, int>)ParentsField.GetValue(relations)!;
        var childrenByParent = (Dictionary<int, List<int>>)ChildrenField.GetValue(relations)!;

        for (var id = 0; id < nodeCount; id++)
        {
            nodes.Add(id, new BenchmarkNode(id));

            if (getParentId(id) is not int parentId)
            {
                continue;
            }

            parents.Add(id, parentId);

            if (!childrenByParent.TryGetValue(parentId, out var children))
            {
                children = new List<int>();
                childrenByParent.Add(parentId, children);
            }

            children.Add(id);
        }

        return hierarchy;
    }

    private static FieldInfo GetField(Type type, string name)
    {
        return type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingFieldException(type.FullName, name);
    }
}

public sealed record BenchmarkNode(int Id) : IHierarchyNode<int>;