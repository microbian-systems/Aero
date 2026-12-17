using TUnit.Core;
using Shouldly;
using Aero.Core.DataStructures.Graphs;
using Bogus;
using AutoFixture;

namespace Aero.DataStructures.Tests;

/// <summary>
/// Represents a class for WeightedGraphTests.
/// </summary>
public class WeightedGraphTests
{
    private readonly Faker _faker = new();
    private readonly Fixture _fixture = new();

    //#region Constructor Tests

        /// <summary>
    /// Constructor_ShouldCreateDirectedGraph_WhenSpecified method.
    /// </summary>
[Test]
    public void Constructor_ShouldCreateDirectedGraph_WhenSpecified()
    {
        var graph = new WeightedGraph<string, int>(directed: true);

        graph.IsDirected.ShouldBeTrue();
    }

        /// <summary>
    /// Constructor_ShouldCreateUndirectedGraph_ByDefault method.
    /// </summary>
[Test]
    public void Constructor_ShouldCreateUndirectedGraph_ByDefault()
    {
        var graph = new WeightedGraph<string, int>(directed: false);

        graph.IsDirected.ShouldBeFalse();
    }

    //#endregion

    //#region Edge Tests

        /// <summary>
    /// AddEdge_ShouldStoreWeight method.
    /// </summary>
[Test]
    public void AddEdge_ShouldStoreWeight()
    {
        var graph = new WeightedGraph<string, int>();
        var weight = _faker.Random.Int(1, 100);

        graph.AddEdge("A", "B", weight);

        graph.TryGetWeight("A", "B", out var storedWeight).ShouldBeTrue();
        storedWeight.ShouldBe(weight);
    }

        /// <summary>
    /// AddEdge_ShouldAutoAddVertices method.
    /// </summary>
[Test]
    public void AddEdge_ShouldAutoAddVertices()
    {
        var graph = new WeightedGraph<int, double>();
        var v1 = _fixture.Create<int>();
        var v2 = _fixture.Create<int>();

        graph.AddEdge(v1, v2, 1.5);

        graph.VertexCount.ShouldBe(2);
    }

        /// <summary>
    /// AddEdge_Undirected_ShouldStoreBidirectional method.
    /// </summary>
[Test]
    public void AddEdge_Undirected_ShouldStoreBidirectional()
    {
        var graph = new WeightedGraph<string, int>(directed: false);
        graph.AddEdge("X", "Y", 10);

        graph.ContainsEdge("X", "Y").ShouldBeTrue();
        graph.ContainsEdge("Y", "X").ShouldBeTrue();
    }

        /// <summary>
    /// AddEdge_Directed_ShouldStoreOneDirection method.
    /// </summary>
[Test]
    public void AddEdge_Directed_ShouldStoreOneDirection()
    {
        var graph = new WeightedGraph<string, int>(directed: true);
        graph.AddEdge("X", "Y", 10);

        graph.ContainsEdge("X", "Y").ShouldBeTrue();
        graph.ContainsEdge("Y", "X").ShouldBeFalse();
    }

        /// <summary>
    /// AddEdge_ShouldIncreaseEdgeCount method.
    /// </summary>
[Test]
    public void AddEdge_ShouldIncreaseEdgeCount()
    {
        var graph = new WeightedGraph<string, int>();

        graph.AddEdge("A", "B", 5);

        graph.EdgeCount.ShouldBe(1);
    }

        /// <summary>
    /// AddEdge_ShouldAcceptVariousWeights method.
    /// </summary>
[Test]
    [Arguments(0)]
    [Arguments(-5)]
    [Arguments(100)]
    public void AddEdge_ShouldAcceptVariousWeights(int weight)
    {
        var graph = new WeightedGraph<string, int>();

        graph.AddEdge("A", "B", weight);

        graph.TryGetWeight("A", "B", out var w).ShouldBeTrue();
        w.ShouldBe(weight);
    }

    //#endregion

    //#region Weight Retrieval Tests

        /// <summary>
    /// TryGetWeight_ShouldReturnFalse_WhenEdgeDoesNotExist method.
    /// </summary>
[Test]
    public void TryGetWeight_ShouldReturnFalse_WhenEdgeDoesNotExist()
    {
        var graph = new WeightedGraph<string, int>();

        graph.TryGetWeight("nonexistent", "edge", out _).ShouldBeFalse();
    }

        /// <summary>
    /// TryGetWeight_ShouldReturnCorrectWeight method.
    /// </summary>
[Test]
    public void TryGetWeight_ShouldReturnCorrectWeight()
    {
        var graph = new WeightedGraph<string, double>();
        var expectedWeight = _faker.Random.Double(0.1, 100.0);
        graph.AddEdge("from", "to", expectedWeight);

        graph.TryGetWeight("from", "to", out var weight).ShouldBeTrue();
        weight.ShouldBe(expectedWeight, 0.0001);
    }

    //#endregion

    //#region GetEdges Tests

        /// <summary>
    /// GetEdges_ShouldReturnAllEdgesWithWeights method.
    /// </summary>
[Test]
    public void GetEdges_ShouldReturnAllEdgesWithWeights()
    {
        var graph = new WeightedGraph<string, int>();
        graph.AddEdge("A", "B", 1);
        graph.AddEdge("B", "C", 2);

        var edges = graph.GetEdges().ToList();

        edges.Count().ShouldBe(2);
        edges.ShouldContain(e => e.Source == "A" && e.Destination == "B" && e.Weight == 1);
        edges.ShouldContain(e => e.Source == "B" && e.Destination == "C" && e.Weight == 2);
    }

    //#endregion

    //#region Neighbors Tests

        /// <summary>
    /// GetNeighborsWithWeights_ShouldReturnCorrectData method.
    /// </summary>
[Test]
    public void GetNeighborsWithWeights_ShouldReturnCorrectData()
    {
        var graph = new WeightedGraph<string, int>();
        graph.AddEdge("center", "n1", 10);
        graph.AddEdge("center", "n2", 20);

        var neighbors = graph.GetNeighborsWithWeights("center");

        neighbors.ShouldContainKey("n1"); //.ShouldBe(10);
        neighbors.ShouldContainKeyAndValue("n1", 10);
        neighbors.ShouldContainKey("n2");
        neighbors.ShouldContainKeyAndValue("n2", 20);
    }

    //#endregion

    //#region Dijkstra Tests

        /// <summary>
    /// Dijkstra_ShouldFindShortestPaths method.
    /// </summary>
[Test]
    public void Dijkstra_ShouldFindShortestPaths()
    {
        var graph = new WeightedGraph<string, int>();
        graph.AddEdge("A", "B", 1);
        graph.AddEdge("B", "C", 2);
        graph.AddEdge("A", "C", 10);

        var distances = graph.Dijkstra("A");

        distances["A"].ShouldBe(0);
        distances["B"].ShouldBe(1);
        distances["C"].ShouldBe(3);
    }

        /// <summary>
    /// Dijkstra_ShouldThrow_WhenStartVertexNotFound method.
    /// </summary>
[Test]
    public void Dijkstra_ShouldThrow_WhenStartVertexNotFound()
    {
        var graph = new WeightedGraph<string, int>();

        Action act = () => graph.Dijkstra("nonexistent");

        act.ShouldThrow<ArgumentException>();
    }

        /// <summary>
    /// Dijkstra_ShouldHandleDisconnectedVertices method.
    /// </summary>
[Test]
    public void Dijkstra_ShouldHandleDisconnectedVertices()
    {
        var graph = new WeightedGraph<string, int>();
        graph.AddVertex("A");
        graph.AddVertex("B");

        var distances = graph.Dijkstra("A");

        distances["B"].ShouldBe(int.MaxValue);
    }

    //#endregion

    //#region Shortest Path Tests

        /// <summary>
    /// GetShortestPath_ShouldReturnCorrectPath method.
    /// </summary>
[Test]
    public void GetShortestPath_ShouldReturnCorrectPath()
    {
        var graph = new WeightedGraph<string, int>();
        graph.AddEdge("A", "B", 1);
        graph.AddEdge("B", "C", 1);
        graph.AddEdge("A", "C", 10);

        var (path, weight) = graph.GetShortestPath("A", "C");

        path.ShouldBe(new[] { "A", "B", "C" });
        weight.ShouldBe(2);
    }

        /// <summary>
    /// GetShortestPath_ShouldReturnEmpty_WhenNoPath method.
    /// </summary>
[Test]
    public void GetShortestPath_ShouldReturnEmpty_WhenNoPath()
    {
        var graph = new WeightedGraph<string, int>();
        graph.AddVertex("A");
        graph.AddVertex("B");

        var (path, _) = graph.GetShortestPath("A", "B");

        path.ShouldBeEmpty();
    }

    //#endregion

    //#region MST Tests

        /// <summary>
    /// GetMinimumSpanningTree_ShouldReturnCorrectEdges method.
    /// </summary>
[Test]
    public void GetMinimumSpanningTree_ShouldReturnCorrectEdges()
    {
        var graph = new WeightedGraph<string, int>(directed: false);
        graph.AddEdge("A", "B", 1);
        graph.AddEdge("B", "C", 2);
        graph.AddEdge("A", "C", 5);

        var mst = graph.GetMinimumSpanningTree();

        mst.EdgeCount.ShouldBe(2);
        mst.ContainsEdge("A", "B").ShouldBeTrue();
        mst.ContainsEdge("B", "C").ShouldBeTrue();
    }

        /// <summary>
    /// GetMinimumSpanningTree_ShouldThrow_ForDirectedGraph method.
    /// </summary>
[Test]
    public void GetMinimumSpanningTree_ShouldThrow_ForDirectedGraph()
    {
        var graph = new WeightedGraph<string, int>(directed: true);

        Action act = () => graph.GetMinimumSpanningTree();

        act.ShouldThrow<InvalidOperationException>();
    }

    //#endregion

    //#region Remove Tests

        /// <summary>
    /// RemoveEdge_ShouldRemoveWeight method.
    /// </summary>
[Test]
    public void RemoveEdge_ShouldRemoveWeight()
    {
        var graph = new WeightedGraph<string, int>();
        graph.AddEdge("A", "B", 5);

        graph.RemoveEdge("A", "B");

        graph.TryGetWeight("A", "B", out _).ShouldBeFalse();
    }

        /// <summary>
    /// RemoveVertex_ShouldRemoveAllIncidentEdges method.
    /// </summary>
[Test]
    public void RemoveVertex_ShouldRemoveAllIncidentEdges()
    {
        var graph = new WeightedGraph<string, int>();
        graph.AddEdge("X", "A", 1);
        graph.AddEdge("A", "Y", 2);

        graph.RemoveVertex("A");

        graph.ContainsEdge("X", "A").ShouldBeFalse();
        graph.ContainsEdge("A", "Y").ShouldBeFalse();
    }

    //#endregion

    //#region Generic Weight Type Tests

        /// <summary>
    /// WeightedGraph_ShouldWorkWithDoubleWeights method.
    /// </summary>
[Test]
    public void WeightedGraph_ShouldWorkWithDoubleWeights()
    {
        var graph = new WeightedGraph<string, double>();

        graph.AddEdge("A", "B", 1.5);
        graph.AddEdge("B", "C", 2.7);

        var distances = graph.Dijkstra("A");
        distances["C"].ShouldBe(4.2, 0.0001);
    }

        /// <summary>
    /// WeightedGraph_ShouldWorkWithLongWeights method.
    /// </summary>
[Test]
    public void WeightedGraph_ShouldWorkWithLongWeights()
    {
        var graph = new WeightedGraph<int, long>();
        var w1 = _fixture.Create<long>();
        var w2 = _fixture.Create<long>();

        graph.AddEdge(1, 2, w1);
        graph.AddEdge(2, 3, w2);

        graph.TryGetWeight(1, 2, out var stored).ShouldBeTrue();
        stored.ShouldBe(w1);
}

    //#endregion
}