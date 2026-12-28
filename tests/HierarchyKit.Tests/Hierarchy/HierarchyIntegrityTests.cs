using HierarchyKit.Abstractions;
using HierarchyKit.Operations;

namespace HierarchyKit.Tests.Hierarchy;

public sealed class HierarchyIntegrityTests
{
    [Fact]
    public void RandomMutations_ShouldKeepNodeAndRelationshipIndexesConsistent()
    {
        var hierarchy = new global::HierarchyKit.Hierarchy<int, IntegrityNode>();
        var model = new HierarchyModel();
        var random = new Random(0x5EED);
        var nextNodeId = 0;

        for (var operationIndex = 0; operationIndex < 300; operationIndex++)
        {
            var operation = model.Nodes.Count == 0 ? 0 : random.Next(4);

            switch (operation)
            {
                case 0:
                {
                    var node = new IntegrityNode(nextNodeId++);
                    var addAsChild = model.InsertionOrder.Count > 0 && random.Next(3) != 0;
                    if (addAsChild)
                    {
                        var parentId = Pick(random, model.InsertionOrder);
                        hierarchy.Add(node, parentId);
                        model.Add(node, parentId);
                    }
                    else
                    {
                        hierarchy.Add(node);
                        model.Add(node, null);
                    }

                    break;
                }
                case 1 when model.Nodes.Count > 1:
                {
                    var nodeId = Pick(random, model.InsertionOrder);
                    var possibleParents = model.InsertionOrder
                        .Where(candidateId => !model.WouldCreateCycle(nodeId, candidateId))
                        .ToArray();

                    if (possibleParents.Length > 0)
                    {
                        var newParentId = Pick(random, possibleParents);
                        hierarchy.Move(nodeId, newParentId);
                        model.Move(nodeId, newParentId);
                    }

                    break;
                }
                case 2:
                {
                    var nodeId = Pick(random, model.InsertionOrder);
                    var behavior = random.Next(2) == 0
                        ? RemoveBehavior.Cascade
                        : RemoveBehavior.PromoteChildren;

                    hierarchy.Remove(nodeId, behavior);
                    model.Remove(nodeId, behavior);
                    break;
                }
                case 3:
                {
                    var nodeId = Pick(random, model.InsertionOrder);
                    var replacement = new IntegrityNode(nodeId);
                    hierarchy.Replace(nodeId, replacement);
                    model.Replace(replacement);
                    break;
                }
            }

            AssertMatchesModel(hierarchy, model);
        }
    }

    private static int Pick(Random random, IReadOnlyList<int> values)
    {
        return values[random.Next(values.Count)];
    }

    private static void AssertMatchesModel(
        global::HierarchyKit.Hierarchy<int, IntegrityNode> hierarchy,
        HierarchyModel model)
    {
        Assert.Equal(model.Nodes.Count, hierarchy.Count);
        Assert.Equal(
            model.InsertionOrder.Where(nodeId => !model.Parents.ContainsKey(nodeId)),
            hierarchy.GetRoots().Select(node => node.Id));

        foreach (var nodeId in model.InsertionOrder)
        {
            Assert.True(hierarchy.TryGet(nodeId, out var actualNode));
            Assert.Same(model.Nodes[nodeId], actualNode);

            var hasExpectedParent = model.Parents.TryGetValue(nodeId, out var expectedParentId);
            Assert.Equal(hasExpectedParent, hierarchy.TryGetParent(nodeId, out var actualParent));
            if (hasExpectedParent)
            {
                Assert.Equal(expectedParentId, actualParent!.Id);
            }

            var expectedChildren = model.Children.TryGetValue(nodeId, out var children)
                ? children
                : new List<int>();
            Assert.Equal(expectedChildren, hierarchy.GetChildren(nodeId).Select(child => child.Id));
        }

        Assert.Equal(
            model.Parents.Count,
            model.Children.Values.Sum(children => children.Count));
    }

    private sealed class HierarchyModel
    {
        public Dictionary<int, IntegrityNode> Nodes { get; } = new();

        public Dictionary<int, int> Parents { get; } = new();

        public Dictionary<int, List<int>> Children { get; } = new();

        public List<int> InsertionOrder { get; } = new();

        public void Add(IntegrityNode node, int? parentId)
        {
            Nodes.Add(node.Id, node);
            InsertionOrder.Add(node.Id);

            if (parentId is int actualParentId)
            {
                Parents.Add(node.Id, actualParentId);
                AddChild(actualParentId, node.Id);
            }
        }

        public void Move(int nodeId, int newParentId)
        {
            if (Parents.TryGetValue(nodeId, out var oldParentId))
            {
                if (oldParentId == newParentId)
                {
                    return;
                }

                RemoveChild(oldParentId, nodeId);
            }

            Parents[nodeId] = newParentId;
            AddChild(newParentId, nodeId);
        }

        public void Remove(int nodeId, RemoveBehavior behavior)
        {
            if (behavior == RemoveBehavior.PromoteChildren)
            {
                PromoteChildren(nodeId);
                return;
            }

            var removedNodeIds = GetSubtree(nodeId);
            if (Parents.TryGetValue(nodeId, out var parentId))
            {
                RemoveChild(parentId, nodeId);
            }

            foreach (var removedNodeId in removedNodeIds)
            {
                Nodes.Remove(removedNodeId);
                Parents.Remove(removedNodeId);
                Children.Remove(removedNodeId);
                InsertionOrder.Remove(removedNodeId);
            }
        }

        public void Replace(IntegrityNode replacement)
        {
            Nodes[replacement.Id] = replacement;
        }

        public bool WouldCreateCycle(int nodeId, int newParentId)
        {
            var currentId = newParentId;
            while (true)
            {
                if (currentId == nodeId)
                {
                    return true;
                }

                if (!Parents.TryGetValue(currentId, out currentId))
                {
                    return false;
                }
            }
        }

        private void PromoteChildren(int nodeId)
        {
            var childIds = Children.TryGetValue(nodeId, out var children)
                ? children.ToArray()
                : Array.Empty<int>();

            if (Parents.TryGetValue(nodeId, out var parentId))
            {
                RemoveChild(parentId, nodeId);
                foreach (var childId in childIds)
                {
                    Parents[childId] = parentId;
                    AddChild(parentId, childId);
                }
            }
            else
            {
                foreach (var childId in childIds)
                {
                    Parents.Remove(childId);
                }
            }

            Nodes.Remove(nodeId);
            Parents.Remove(nodeId);
            Children.Remove(nodeId);
            InsertionOrder.Remove(nodeId);
        }

        private List<int> GetSubtree(int nodeId)
        {
            var subtree = new List<int>();
            var pending = new Stack<int>();
            pending.Push(nodeId);

            while (pending.Count > 0)
            {
                var currentId = pending.Pop();
                subtree.Add(currentId);

                if (Children.TryGetValue(currentId, out var children))
                {
                    foreach (var childId in children)
                    {
                        pending.Push(childId);
                    }
                }
            }

            return subtree;
        }

        private void AddChild(int parentId, int childId)
        {
            if (!Children.TryGetValue(parentId, out var children))
            {
                children = new List<int>();
                Children.Add(parentId, children);
            }

            children.Add(childId);
        }

        private void RemoveChild(int parentId, int childId)
        {
            var children = Children[parentId];
            children.Remove(childId);
            if (children.Count == 0)
            {
                Children.Remove(parentId);
            }
        }
    }

    private sealed record IntegrityNode(int Id) : IHierarchyNode<int>;
}
