# HierarchyKit

HierarchyKit is a .NET library for storing and operating on hierarchical data without adding hierarchy-specific state to domain objects. It supports a forest of trees: each node has zero or one parent, and any number of children.

## Features

- Stores parent-child relations separately from domain models.
- Prevents duplicate identifiers and cycles.
- Adds, moves, and removes nodes.
- Supports `PromoteChildren` and `Cascade` removal strategies.
- Traverses descendants with depth-first search by default or breadth-first search on demand.
- Traverses ancestors from the immediate parent to the root.
- Gets the complete path from a root to a node with `GetPath`.
- Controls a moved node's position among its new parent's children with `MoveOptions`.
- Preserves node insertion order for roots and sibling insertion order for children and traversal.

## Requirements

The current MVP targets .NET 8 and .NET 10 (`net8.0;net10.0`).

## Quick start

```csharp
using HierarchyKit;
using HierarchyKit.Abstractions;

public sealed record Department(Guid Id, string Name) : IHierarchyNode<Guid>;

var hierarchy = new Hierarchy<Guid, Department>();

var company = new Department(Guid.NewGuid(), "Company");
var engineering = new Department(Guid.NewGuid(), "Engineering");
var platform = new Department(Guid.NewGuid(), "Platform");

hierarchy.Add(company);
hierarchy.Add(engineering, company.Id);
hierarchy.Add(platform, engineering.Id);
```

The domain model only needs to expose its identity through `IHierarchyNode<TKey>` to participate in the hierarchy. `Hierarchy` owns all parent-child relationships.

## Querying the structure

```csharp
var roots = hierarchy.GetRoots();
var children = hierarchy.GetChildren(company.Id);

if (hierarchy.TryGetParent(platform.Id, out var parent))
{
    Console.WriteLine(parent.Name); // Engineering
}

var ancestors = hierarchy.Ancestors(platform.Id);
var path = hierarchy.GetPath(platform.Id);
var descendants = hierarchy.Descendants(company.Id);
```

`GetPath` returns the chain from the root through the requested node, inclusive. `Ancestors` returns ancestors nearest-first and does not include the starting node. `GetRoots` returns roots in node insertion order. `GetChildren` preserves child insertion order, and DFS/BFS preserve that sibling order while traversing. `Descendants` uses depth-first traversal by default.

Use breadth-first traversal or restrict results by depth with `SearchOptions`:

```csharp
using HierarchyKit.Search;

var breadthFirst = hierarchy.Descendants(
    company.Id,
    new SearchOptions
    {
        Traversal = new TraversalOptions
        {
            Strategy = TraversalStrategy.BreadthFirst,
            MaxDepth = 2
        }
    });
```

## Mutating the structure

Move a node and its complete subtree under a new parent:

```csharp
hierarchy.Move(platform.Id, company.Id);
```

By default, the node is appended to the new parent's children. Moving it under its current parent without options is a no-op. Use `MoveOptions.Index` to insert it at a specific zero-based position (`0` means first, and the number of destination children means last). When reordering under the same parent, the index is applied after the node is removed from its current position. An invalid index throws `ArgumentOutOfRangeException` without changing the hierarchy:

```csharp
using HierarchyKit.Operations;

hierarchy.Move(platform.Id, company.Id, new MoveOptions { Index = 0 });
```

Remove a node while promoting its direct children to its parent:

```csharp
hierarchy.Remove(engineering.Id);
```

Or remove a complete subtree:

```csharp
using HierarchyKit.Operations;

hierarchy.Remove(engineering.Id, RemoveBehavior.Cascade);
```

Replace the data object for an existing identifier without changing its parent or children:

```csharp
var renamedPlatform = new Department(platform.Id, "Core platform");
hierarchy.Replace(platform.Id, renamedPlatform);
```

Remove all nodes and relationships:

```csharp
hierarchy.Clear();
```

## Invariants

- Node identifiers are unique according to the configured `IEqualityComparer<TKey>`.
- A node cannot be its own parent.
- A node has at most one parent.
- Moving a node cannot create a cycle.
- Root nodes have no parent; a hierarchy may contain multiple roots.
- `GetRoots` returns root nodes in their original node insertion order; moving a node does not change its position in that order.
- Every parent-child relation is represented consistently in both directions: a child listed under a parent has that parent, and every parent entry has the child in the corresponding child collection.
- A child cannot appear more than once in a parent's child collection.
- All relation lookups and mutations use the configured `IEqualityComparer<TKey>`.
- Sibling insertion order is preserved by relation mutations and queries.

## Mutation guarantees

Individual relationship mutations are designed to be failure-atomic: they either complete successfully or leave the relationship indexes unchanged. Relation state is prepared before it is committed, so an exception during a single `Add`, `Remove`, `Move`, or `Clear` relation mutation does not leave the parent and child indexes partially updated.

This is an exception-safety guarantee for a single relationship mutation, not a concurrency guarantee. It does not make the hierarchy thread-safe and does not provide a snapshot while another operation is running.

`Remove` with either `PromoteChildren` or `Cascade` prepares replacement node and relation indexes before committing them. If preparation fails, the existing hierarchy remains unchanged. This is an exception-safety guarantee, not a concurrency guarantee; the hierarchy is still not thread-safe and does not provide snapshots during concurrent access.

## Thread safety

`Hierarchy` is not thread-safe.

Concurrent access and synchronization are the responsibility of the consumer. Callers must synchronize concurrent reads and mutations when a hierarchy instance is shared between threads.

Individual relationship mutations are designed to preserve internal relationship consistency and should either complete successfully or leave the relationship indexes unchanged. This guarantee applies to the relationship indexes for the individual mutation; it does not provide synchronization between concurrent operations or transactional rollback for composite hierarchy operations.

HierarchyKit does not synchronize mutations of the state of user-defined node objects. If node instances contain mutable business state, that state must be synchronized by the consumer independently of the hierarchy.

## Benchmarks

The repository contains a separate BenchmarkDotNet project for measuring the in-memory implementation:

```bash
dotnet run --project benchmarks/HierarchyKit.Benchmarks/HierarchyKit.Benchmarks.csproj --framework net10.0 -c Release -- --filter "*HierarchyMutationBenchmarks.MoveLeaf*" --job Dry
```

The benchmark matrix covers hierarchies with 100, 1,000, 5,000, 10,000, and 100,000 nodes. It measures adding a node, moving a leaf or a large subtree, cascade-removing a leaf or small/large subtree, promoting many children, repeated moves between parents, direct-child lookup, and full or depth-limited descendant traversal. Traversal benchmarks include both deep and wide trees. `MemoryDiagnoser` reports allocated bytes and Gen 0 collections in addition to elapsed time.

Each mutating benchmark uses iteration setup to create a fresh hierarchy before its measured call; BenchmarkDotNet runs one workload invocation per iteration when iteration setup is used, and hierarchy construction is not part of the measured operation. The benchmark-only fixture builder seeds valid relation indexes in linear time instead of using repeated `Add` calls, whose copy-on-write behavior would make building large fixtures prohibitively expensive. Measured operations still call the public API. The repeated-move scenario alternates the same leaf between two parents so every operation performs a move rather than becoming a no-op. The mutation benchmarks are particularly useful for tracking the cost of the current failure-atomic copy-on-write implementation. Each mutation prepares copies of the relation indexes before commit, so its allocation and latency can grow with hierarchy size. Benchmark results are environment-dependent and should be compared on the same hardware and runtime configuration, using the same build configuration and runtime.

Run the short job to smoke-test the benchmark matrix, or omit `--job short` for the default BenchmarkDotNet jobs when collecting results for optimization decisions:

```bash
dotnet run --project benchmarks/HierarchyKit.Benchmarks/HierarchyKit.Benchmarks.csproj --framework net10.0 -c Release
```

Persistence and database access are outside the scope of these benchmarks and are not part of the current MVP.

## Publishing

The repository contains a GitHub Actions workflow for publishing to NuGet.org. To publish a
release:

1. Configure NuGet.org Trusted Publishing for this GitHub repository and workflow.
2. Add your NuGet.org username to the GitHub repository as an Actions secret named
   `NUGET_USER`.
3. Ensure the release commit is on `main`, run the tests, then create and push a SemVer tag. For version 0.2.0:

   ```bash
   git checkout main
   git pull --ff-only origin main
   dotnet test tests/HierarchyKit.Tests/HierarchyKit.Tests.csproj --configuration Release
   git tag -a v0.2.0 -m "Release v0.2.0"
   git push origin v0.2.0
   ```

Pushing the tag starts the GitHub Actions workflow. It restores the solution, tests both target
frameworks, creates the package using the version from the tag, and publishes the `.nupkg` and
`.snupkg` files. Check the workflow run before announcing the release. NuGet package versions are
immutable, so each release must use a new version.

## Status

The project is currently an MVP.

## Runnable example

The repository includes a console application with inline comments demonstrating the full lifecycle: adding nodes, querying roots, parents and paths, DFS/BFS traversal, moving and reordering nodes, both removal behaviors, replacement, and clearing the hierarchy.

Run it from the repository root:

```bash
dotnet run --project examples/HierarchyKit.Examples --framework net10.0
```

Use `--framework net8.0` instead to run the example on .NET 8.
