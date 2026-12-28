namespace HierarchyKit.Abstractions;

/// <summary>
/// Defines the relationships between nodes in a hierarchy,
/// including parent-child relationships and operations to manage them.
/// </summary>
/// <typeparam name="TKey"></typeparam>
internal interface IHierarchyRelations<TKey> where TKey : notnull
{
    bool HasParent(TKey nodeId);

    bool TryGetParent(TKey nodeId, out TKey parentId);

    IReadOnlyCollection<TKey> GetChildren(TKey nodeId);

    void Add(TKey parentId, TKey childId);

    void Remove(TKey parentId, TKey childId);

    void Move(TKey nodeId, TKey newParentId);

    void Move(TKey nodeId, TKey newParentId, int? index);

    PreparedHierarchyRelations<TKey> PreparePromoteChildren(
        TKey nodeId,
        bool hasParent,
        TKey parentId,
        IReadOnlyCollection<TKey> childIds);

    PreparedHierarchyRelations<TKey> PrepareRemoveSubtree(
        TKey nodeId,
        bool hasParent,
        TKey parentId,
        IReadOnlyCollection<TKey> subtreeNodeIds);

    void Commit(PreparedHierarchyRelations<TKey> preparedRelations);

    void Clear();
}

internal sealed class PreparedHierarchyRelations<TKey>
    where TKey : notnull
{
    internal PreparedHierarchyRelations(
        Dictionary<TKey, TKey> parents,
        Dictionary<TKey, List<TKey>> childrenByParent)
    {
        ArgumentNullException.ThrowIfNull(parents);
        ArgumentNullException.ThrowIfNull(childrenByParent);

        Parents = parents;
        ChildrenByParent = childrenByParent;
    }

    internal Dictionary<TKey, TKey> Parents { get; }

    internal Dictionary<TKey, List<TKey>> ChildrenByParent { get; }
}
