using TUnit.Core;
using Shouldly;
using Aero.Core.DataStructures.Graphs;
using Bogus;
using AutoFixture;
using Humanizer;

namespace Aero.DataStructures.Tests;

/// <summary>
/// Represents a class for PropertyGraphTests.
/// </summary>
public class PropertyGraphTests
{
    private readonly Faker _faker = new();
    private readonly Fixture _fixture = new();

    //#region Vertex Tests

        /// <summary>
    /// AddVertex_ShouldCreateVertexWithLabel method.
    /// </summary>
[Test]
    public void AddVertex_ShouldCreateVertexWithLabel()
    {
        var graph = new PropertyGraph<string, long>();
        var id = _fixture.Create<string>();
        var label = "Person".Humanize();

        var vertex = graph.AddVertex(id, label);

        vertex.ShouldNotBeNull();
        vertex!.Id.ShouldBe(id);
        vertex.Label.ShouldBe(label);
    }

        /// <summary>
    /// AddVertex_ShouldStoreProperties method.
    /// </summary>
[Test]
    public void AddVertex_ShouldStoreProperties()
    {
        var graph = new PropertyGraph<string, long>();
        var props = new Dictionary<string, object>
        {
            ["name"] = "Alice",
            ["age"] = 30
        };

        var vertex = graph.AddVertex("v1", "Person", props);

        vertex!.Properties["name"].ShouldBe("Alice");
        vertex!.Properties["age"].ShouldBe(30);
    }

        /// <summary>
    /// AddVertex_ShouldReturnNull_WhenDuplicate method.
    /// </summary>
[Test]
    public void AddVertex_ShouldReturnNull_WhenDuplicate()
    {
        var graph = new PropertyGraph<string, long>();
        graph.AddVertex("duplicate", "Type");

        var result = graph.AddVertex("duplicate", "OtherType");

        result.ShouldBeNull();
    }

        /// <summary>
    /// GetVertex_ShouldReturnVertex method.
    /// </summary>
[Test]
    public void GetVertex_ShouldReturnVertex()
    {
        var graph = new PropertyGraph<int, long>();
        var id = _fixture.Create<int>();
        graph.AddVertex(id, "Node");

        var vertex = graph.GetVertex(id);

        vertex.ShouldNotBeNull();
        vertex!.Id.ShouldBe(id);
    }

        /// <summary>
    /// GetVerticesByLabel_ShouldFilterCorrectly method.
    /// </summary>
[Test]
    public void GetVerticesByLabel_ShouldFilterCorrectly()
    {
        var graph = new PropertyGraph<string, long>();
        graph.AddVertex("p1", "Person");
        graph.AddVertex("p2", "Person");
        graph.AddVertex("c1", "Company");

        var persons = graph.GetVerticesByLabel("Person").ToList();

        persons.Count().ShouldBe(2);
        persons.All(p => p.Label == "Person").ShouldBeTrue();
    }

    //#endregion

    //#region Edge Tests

        /// <summary>
    /// AddEdge_ShouldCreateEdgeWithLabel method.
    /// </summary>
[Test]
    public void AddEdge_ShouldCreateEdgeWithLabel()
    {
        var graph = new PropertyGraph<string, long>();
        graph.AddVertex("a", "Person");
        graph.AddVertex("b", "Person");

        var edge = graph.AddEdge("a", "b", 1, "KNOWS");

        edge.ShouldNotBeNull();
        edge!.SourceId.ShouldBe("a");
        edge.TargetId.ShouldBe("b");
        edge.Label.ShouldBe("KNOWS");
    }

        /// <summary>
    /// AddEdge_ShouldStoreProperties method.
    /// </summary>
[Test]
    public void AddEdge_ShouldStoreProperties()
    {
        var graph = new PropertyGraph<string, long>();
        graph.AddVertex("a", "Person");
        graph.AddVertex("b", "Person");
        var props = new Dictionary<string, object> { ["since"] = 2020 };

        var edge = graph.AddEdge("a", "b", 1, "FRIEND", props);

        edge!.Properties["since"].ShouldBe(2020);
    }

        /// <summary>
    /// AddEdge_ShouldReturnNull_WhenVerticesNotExist method.
    /// </summary>
[Test]
    public void AddEdge_ShouldReturnNull_WhenVerticesNotExist()
    {
        var graph = new PropertyGraph<string, long>();

        var edge = graph.AddEdge("nonexistent1", "nonexistent2", 1, "EDGE");

        edge.ShouldBeNull();
    }

        /// <summary>
    /// GetEdge_ShouldReturnEdge method.
    /// </summary>
[Test]
    public void GetEdge_ShouldReturnEdge()
    {
        var graph = new PropertyGraph<string, int>();
        graph.AddVertex("a", "Node");
        graph.AddVertex("b", "Node");
        graph.AddEdge("a", "b", 42, "LINKS");

        var edge = graph.GetEdge(42);

        edge.ShouldNotBeNull();
        edge!.Id.ShouldBe(42);
    }

    //#endregion

    //#region Traversal Tests

        /// <summary>
    /// GetOutEdges_ShouldReturnOutgoingEdges method.
    /// </summary>
[Test]
    public void GetOutEdges_ShouldReturnOutgoingEdges()
    {
        var graph = new PropertyGraph<string, int>();
        graph.AddVertex("center", "Node");
        graph.AddVertex("neighbor1", "Node");
        graph.AddVertex("neighbor2", "Node");
        graph.AddEdge("center", "neighbor1", 1, "CONNECTS");
        graph.AddEdge("center", "neighbor2", 2, "CONNECTS");

        var outEdges = graph.GetOutEdges("center").ToList();

        outEdges.Count().ShouldBe(2);
    }

        /// <summary>
    /// GetOutEdges_WithLabel_ShouldFilter method.
    /// </summary>
[Test]
    public void GetOutEdges_WithLabel_ShouldFilter()
    {
        var graph = new PropertyGraph<string, int>();
        graph.AddVertex("a", "Node");
        graph.AddVertex("b", "Node");
        graph.AddVertex("c", "Node");
        graph.AddEdge("a", "b", 1, "FRIEND");
        graph.AddEdge("a", "c", 2, "ENEMY");

        var friendEdges = graph.GetOutEdges("a", "FRIEND").ToList();

        friendEdges.ShouldHaveSingleItem();
        friendEdges[0].TargetId.ShouldBe("b");
    }

        /// <summary>
    /// GetInEdges_ShouldReturnIncomingEdges method.
    /// </summary>
[Test]
    public void GetInEdges_ShouldReturnIncomingEdges()
    {
        var graph = new PropertyGraph<string, int>();
        graph.AddVertex("a", "Node");
        graph.AddVertex("b", "Node");
        graph.AddVertex("target", "Node");
        graph.AddEdge("a", "target", 1, "CONNECTS");
        graph.AddEdge("b", "target", 2, "CONNECTS");

        var inEdges = graph.GetInEdges("target").ToList();

        inEdges.Count().ShouldBe(2);
    }

        /// <summary>
    /// GetOutNeighbors_ShouldReturnTargetVertices method.
    /// </summary>
[Test]
    public void GetOutNeighbors_ShouldReturnTargetVertices()
    {
        var graph = new PropertyGraph<string, int>();
        graph.AddVertex("start", "Node");
        graph.AddVertex("end1", "Node");
        graph.AddVertex("end2", "Node");
        graph.AddEdge("start", "end1", 1, "LINKS");
        graph.AddEdge("start", "end2", 2, "LINKS");

        var neighbors = graph.GetOutNeighbors("start").ToList();

        neighbors.Select(n => n.Id).ShouldBe(new[] { "end1", "end2" });
    }

    //#endregion

    //#region Query Tests

        /// <summary>
    /// FindVertices_ShouldFindByProperty method.
    /// </summary>
[Test]
    public void FindVertices_ShouldFindByProperty()
    {
        var graph = new PropertyGraph<string, int>();
        graph.AddVertex("alice", "Person", new Dictionary<string, object> { ["city"] = "NYC" });
        graph.AddVertex("bob", "Person", new Dictionary<string, object> { ["city"] = "NYC" });
        graph.AddVertex("charlie", "Person", new Dictionary<string, object> { ["city"] = "LA" });

        var nycResidents = graph.FindVertices("city", "NYC").ToList();

        nycResidents.Count().ShouldBe(2);
    }

        /// <summary>
    /// FindEdges_ShouldFindByProperty method.
    /// </summary>
[Test]
    public void FindEdges_ShouldFindByProperty()
    {
        var graph = new PropertyGraph<string, int>();
        graph.AddVertex("a", "Node");
        graph.AddVertex("b", "Node");
        graph.AddVertex("c", "Node");
        graph.AddEdge("a", "b", 1, "LINKS", new Dictionary<string, object> { ["weight"] = 5 });
        graph.AddEdge("b", "c", 2, "LINKS", new Dictionary<string, object> { ["weight"] = 5 });
        graph.AddEdge("a", "c", 3, "LINKS", new Dictionary<string, object> { ["weight"] = 10 });

        var weight5Edges = graph.FindEdges("weight", 5).ToList();

        weight5Edges.Count().ShouldBe(2);
    }

    //#endregion

    //#region Pattern Matching Tests

        /// <summary>
    /// MatchPattern_ShouldReturnMatchingTriples method.
    /// </summary>
[Test]
    public void MatchPattern_ShouldReturnMatchingTriples()
    {
        var graph = new PropertyGraph<string, int>();
        graph.AddVertex("alice", "Person");
        graph.AddVertex("bob", "Person");
        graph.AddVertex("charlie", "Person");
        graph.AddEdge("alice", "bob", 1, "KNOWS");
        graph.AddEdge("alice", "charlie", 2, "KNOWS");

        var patterns = graph.MatchPattern("alice", "KNOWS").ToList();

        patterns.Count().ShouldBe(2);
        patterns.All(p => p.Source.Id == "alice").ShouldBeTrue();
    }

        /// <summary>
    /// MatchTwoHop_ShouldFindPaths method.
    /// </summary>
[Test]
    public void MatchTwoHop_ShouldFindPaths()
    {
        var graph = new PropertyGraph<string, int>();
        graph.AddVertex("a", "Node");
        graph.AddVertex("b", "Node");
        graph.AddVertex("c", "Node");
        graph.AddVertex("d", "Node");
        graph.AddEdge("a", "b", 1, "FIRST");
        graph.AddEdge("b", "c", 2, "SECOND");
        graph.AddEdge("b", "d", 3, "SECOND");

        var results = graph.MatchTwoHop("a", "FIRST", "SECOND").ToList();

        results.Count().ShouldBe(2);
    }

    //#endregion

    //#region Remove Tests

        /// <summary>
    /// RemoveVertex_ShouldRemoveIncidentEdges method.
    /// </summary>
[Test]
    public void RemoveVertex_ShouldRemoveIncidentEdges()
    {
        var graph = new PropertyGraph<string, int>();
        graph.AddVertex("remove", "Node");
        graph.AddVertex("keep", "Node");
        graph.AddEdge("remove", "keep", 1, "LINKS");
        graph.AddEdge("keep", "remove", 2, "LINKS");

        graph.RemoveVertex("remove");

        graph.EdgeCount.ShouldBe(0);
    }

        /// <summary>
    /// RemoveEdge_ShouldNotRemoveVertices method.
    /// </summary>
[Test]
    public void RemoveEdge_ShouldNotRemoveVertices()
    {
        var graph = new PropertyGraph<string, int>();
        graph.AddVertex("a", "Node");
        graph.AddVertex("b", "Node");
        graph.AddEdge("a", "b", 1, "LINKS");

        graph.RemoveEdge(1);

        graph.VertexCount.ShouldBe(2);
        graph.EdgeCount.ShouldBe(0);
    }

    //#endregion

    //#region Count Tests

        /// <summary>
    /// Counts_ShouldBeAccurate method.
    /// </summary>
[Test]
    public void Counts_ShouldBeAccurate()
    {
        var graph = new PropertyGraph<int, int>();
        var numVertices = 10;
        var numEdges = 5;

        for (int i = 0; i < numVertices; i++)
            graph.AddVertex(i, "Node");

        for (int i = 0; i < numEdges; i++)
            graph.AddEdge(i, i + 1, i, "LINKS");

        graph.VertexCount.ShouldBe(numVertices);
        graph.EdgeCount.ShouldBe(numEdges);
    }

    //#endregion

    //#region Clear Tests

        /// <summary>
    /// Clear_ShouldRemoveAllData method.
    /// </summary>
[Test]
    public void Clear_ShouldRemoveAllData()
    {
        var graph = new PropertyGraph<string, int>();
        graph.AddVertex("v1", "Type", new Dictionary<string, object> { ["x"] = 1 });
        graph.AddVertex("v2", "Type");
        graph.AddEdge("v1", "v2", 1, "EDGE");

        graph.Clear();

        graph.VertexCount.ShouldBe(0);
        graph.EdgeCount.ShouldBe(0);
}

    //#endregion
}