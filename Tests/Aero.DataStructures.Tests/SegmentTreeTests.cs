using TUnit.Core;
using Shouldly;
using Aero.Core.DataStructures.Trees;

namespace Aero.DataStructures.Tests;

/// <summary>
/// Represents a class for SegmentTreeTests.
/// </summary>
public class SegmentTreeTests
{
        /// <summary>
    /// Query_Returns_Correct_Sum method.
    /// </summary>
[Test]
    public void Query_Returns_Correct_Sum()
    {
        // Arrange
        var data = new[] { 1, 3, 5, 7, 9, 11 };
        var segTree = new SegmentTree(data);

        // Act
        var sum = segTree.Query(1, 3);

        // Assert
        sum.ShouldBe(15); // 3 + 5 + 7
    }

        /// <summary>
    /// Update_And_Query_Returns_Correct_Sum method.
    /// </summary>
[Test]
    public void Update_And_Query_Returns_Correct_Sum()
    {
        // Arrange
        var data = new[] { 1, 3, 5, 7, 9, 11 };
        var segTree = new SegmentTree(data);
            
        // Act
        segTree.Update(2, 6);
        var sum = segTree.Query(1, 3);

        // Assert
        sum.ShouldBe(16);
// 3 + 6 + 7
    }
}