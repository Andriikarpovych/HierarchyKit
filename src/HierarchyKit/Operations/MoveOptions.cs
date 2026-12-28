namespace HierarchyKit.Operations;

/// <summary>
/// Configures the position of a node when it is moved under a new parent.
/// </summary>
public sealed class MoveOptions
{
    /// <summary>
    /// Gets the zero-based index at which to insert the node among the destination parent's children.
    /// If omitted, the node is appended. When moving within the same parent, the index is applied after
    /// the node has been removed from its current position.
    /// </summary>
    public int? Index { get; init; }
}
