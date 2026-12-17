using TUnit.Core;
using Shouldly;
using Aero.Core.DataStructures.Trees;

namespace Aero.DataStructures.Tests;

/// <summary>
/// Represents a class for RTreeTests.
/// </summary>
public class RTreeTests
{
        /// <summary>
    /// Insert_And_Search_Success method.
    /// </summary>
[Test]
    [Skip("R-Tree insert is not fully implemented")]
    public void Insert_And_Search_Success()
    {
        // Arrange
        var rtree = new RTree();
        rtree.Insert(new Point(1, 1));
        rtree.Insert(new Point(5, 5));
        rtree.Insert(new Point(10, 10));

        var searchArea = new Mbr(new Point(0, 0), new Point(6, 6));
            
        // Act
        var found = rtree.Search(searchArea).ToList();

        // Assert
        found.Count().ShouldBe(2);
        found.ShouldContain(p => p.X == 1 && p.Y == 1);
        found.ShouldContain(p => p.X == 5 && p.Y == 5);
}
}