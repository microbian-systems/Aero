using TUnit.Core;
using Shouldly;
using Aero.Core.DataStructures.Trees;

namespace Aero.DataStructures.Tests;

/// <summary>
/// Represents a class for IntervalTreeTests.
/// </summary>
public class IntervalTreeTests
{
        /// <summary>
    /// SearchOverlapping_Returns_Correct_Intervals method.
    /// </summary>
[Test]
    public void SearchOverlapping_Returns_Correct_Intervals()
    {
        // Arrange
        var intervalTree = new IntervalTree();
        intervalTree.Insert(new Interval(15, 20));
        intervalTree.Insert(new Interval(10, 30));
        intervalTree.Insert(new Interval(17, 19));
        intervalTree.Insert(new Interval(5, 20));

        // Act
        var overlapping = intervalTree.SearchOverlapping(new Interval(12, 16)).ToList();

        // Assert
        overlapping.Count().ShouldBe(3);
        overlapping.ShouldContain(i => i.Start == 15 && i.End == 20);
        overlapping.ShouldContain(i => i.Start == 10 && i.End == 30);
        overlapping.ShouldContain(i => i.Start == 5 && i.End == 20);
}
}