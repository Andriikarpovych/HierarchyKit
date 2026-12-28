using HierarchyKit.Hierarchy;

namespace HierarchyKit.Tests.Hierarchy;

public sealed class TreeRelationsTests
{
    [Fact]
    public void Move_ShouldUseConfiguredComparer_WhenRemovingFromOldParent()
    {
        var relations = new TreeRelations<string>(StringComparer.OrdinalIgnoreCase);
        relations.Add("Root", "Child");
        relations.Add("Other", "Sibling");

        relations.Move("child", "OTHER");

        Assert.Empty(relations.GetChildren("root"));
        Assert.Equal(new[] { "Sibling", "Child" }, relations.GetChildren("other"));
        Assert.True(relations.TryGetParent("CHILD", out var parent));
        Assert.Equal("OTHER", parent);
    }

    [Fact]
    public void Remove_ShouldUseConfiguredComparer_WhenRemovingFromParent()
    {
        var relations = new TreeRelations<string>(StringComparer.OrdinalIgnoreCase);
        relations.Add("Root", "Child");

        relations.Remove("root", "CHILD");

        Assert.Empty(relations.GetChildren("ROOT"));
        Assert.False(relations.TryGetParent("child", out _));
    }

    [Fact]
    public void Add_ShouldLeaveRelationsUnchanged_WhenComparerThrows()
    {
        var comparer = new ThrowingComparer();
        var relations = new TreeRelations<string>(comparer);
        relations.Add("Root", "Existing");

        comparer.ThrowOnCall = 1;

        Assert.Throws<InvalidOperationException>(
            () => relations.Add("Root", "New"));

        comparer.ThrowOnCall = null;

        Assert.Equal(new[] { "Existing" }, relations.GetChildren("Root"));
        Assert.False(relations.TryGetParent("New", out _));
    }

    [Fact]
    public void Move_ShouldLeaveRelationsUnchanged_WhenComparerThrowsDuringPreparation()
    {
        var comparer = new ThrowingComparer();
        var relations = new TreeRelations<string>(comparer);
        relations.Add("Old", "Child");
        relations.Add("New", "Existing");

        comparer.ThrowOnCall = 1;

        Assert.Throws<InvalidOperationException>(
            () => relations.Move("Child", "New"));

        comparer.ThrowOnCall = null;

        Assert.Equal(new[] { "Child" }, relations.GetChildren("Old"));
        Assert.Equal(new[] { "Existing" }, relations.GetChildren("New"));
        Assert.True(relations.TryGetParent("Child", out var parent));
        Assert.Equal("Old", parent);
    }

    [Fact]
    public void Remove_ShouldLeaveRelationsUnchanged_WhenComparerThrowsDuringPreparation()
    {
        var comparer = new ThrowingComparer();
        var relations = new TreeRelations<string>(comparer);
        relations.Add("Root", "Child");

        comparer.ThrowOnCall = 1;

        Assert.Throws<InvalidOperationException>(
            () => relations.Remove("Root", "Child"));

        comparer.ThrowOnCall = null;

        Assert.Equal(new[] { "Child" }, relations.GetChildren("Root"));
        Assert.True(relations.TryGetParent("Child", out var parent));
        Assert.Equal("Root", parent);
    }

    [Fact]
    public void PreparePromoteChildren_ShouldCommitAllRelationsTogether_AndPreserveOrder()
    {
        var relations = new TreeRelations<int>();
        relations.Add(0, 1);
        relations.Add(0, 2);
        relations.Add(0, 3);
        relations.Add(2, 4);
        relations.Add(2, 5);

        var prepared = relations.PreparePromoteChildren(2, true, 0, new[] { 4, 5 });

        Assert.Equal(new[] { 1, 2, 3 }, relations.GetChildren(0));
        Assert.Equal(new[] { 4, 5 }, relations.GetChildren(2));

        relations.Commit(prepared);

        Assert.Equal(new[] { 1, 3, 4, 5 }, relations.GetChildren(0));
        Assert.Empty(relations.GetChildren(2));
        Assert.False(relations.TryGetParent(2, out _));
        Assert.True(relations.TryGetParent(4, out var firstChildParent));
        Assert.Equal(0, firstChildParent);
        Assert.True(relations.TryGetParent(5, out var secondChildParent));
        Assert.Equal(0, secondChildParent);
    }

    [Fact]
    public void PrepareRemoveSubtree_ShouldRemoveAllSubtreeRelationsInOneCommit()
    {
        var relations = new TreeRelations<int>();
        relations.Add(0, 1);
        relations.Add(0, 4);
        relations.Add(1, 2);
        relations.Add(2, 3);

        var prepared = relations.PrepareRemoveSubtree(1, true, 0, new[] { 1, 2, 3 });

        Assert.Equal(new[] { 1, 4 }, relations.GetChildren(0));
        Assert.Equal(new[] { 2 }, relations.GetChildren(1));

        relations.Commit(prepared);

        Assert.Equal(new[] { 4 }, relations.GetChildren(0));
        Assert.Empty(relations.GetChildren(1));
        Assert.Empty(relations.GetChildren(2));
        Assert.False(relations.TryGetParent(1, out _));
        Assert.False(relations.TryGetParent(2, out _));
        Assert.False(relations.TryGetParent(3, out _));
        Assert.True(relations.TryGetParent(4, out var remainingParent));
        Assert.Equal(0, remainingParent);
    }

    [Fact]
    public void PreparePromoteChildren_ShouldLeaveRelationsUnchanged_WhenComparerThrows()
    {
        var comparer = new ThrowingComparer();
        var relations = new TreeRelations<string>(comparer);
        relations.Add("Root", "Node");
        relations.Add("Node", "Child");

        comparer.ThrowOnCall = 1;

        Assert.Throws<InvalidOperationException>(
            () => relations.PreparePromoteChildren("Node", true, "Root", new[] { "Child" }));

        comparer.ThrowOnCall = null;

        Assert.Equal(new[] { "Node" }, relations.GetChildren("Root"));
        Assert.Equal(new[] { "Child" }, relations.GetChildren("Node"));
        Assert.True(relations.TryGetParent("Child", out var parent));
        Assert.Equal("Node", parent);
    }

    [Fact]
    public void PrepareRemoveSubtree_ShouldLeaveRelationsUnchanged_WhenComparerThrows()
    {
        var comparer = new ThrowingComparer();
        var relations = new TreeRelations<string>(comparer);
        relations.Add("Root", "Node");
        relations.Add("Node", "Child");

        comparer.ThrowOnCall = 1;

        Assert.Throws<InvalidOperationException>(
            () => relations.PrepareRemoveSubtree("Node", true, "Root", new[] { "Node", "Child" }));

        comparer.ThrowOnCall = null;

        Assert.Equal(new[] { "Node" }, relations.GetChildren("Root"));
        Assert.Equal(new[] { "Child" }, relations.GetChildren("Node"));
        Assert.True(relations.TryGetParent("Child", out var parent));
        Assert.Equal("Node", parent);
    }

    private sealed class ThrowingComparer : IEqualityComparer<string>
    {
        private int _callCount;
        private int? _throwOnCall;

        public int? ThrowOnCall
        {
            get => _throwOnCall;
            set
            {
                _throwOnCall = value;
                _callCount = 0;
            }
        }

        public bool Equals(string? x, string? y)
        {
            ThrowIfRequired();
            return StringComparer.OrdinalIgnoreCase.Equals(x, y);
        }

        public int GetHashCode(string obj)
        {
            ThrowIfRequired();
            return StringComparer.OrdinalIgnoreCase.GetHashCode(obj);
        }

        private void ThrowIfRequired()
        {
            _callCount++;

            if (_throwOnCall == _callCount)
            {
                throw new InvalidOperationException("Injected comparer failure.");
            }
        }
    }
}
