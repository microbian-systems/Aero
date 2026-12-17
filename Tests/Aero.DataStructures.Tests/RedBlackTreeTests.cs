using TUnit.Core;
using Shouldly;
using Aero.Core.DataStructures.Trees;

namespace Aero.DataStructures.Tests;

/// <summary>
/// Represents a class for RedBlackTreeTests.
/// </summary>
public class RedBlackTreeTests
{
        /// <summary>
    /// Insert_And_Balance_Test method.
    /// </summary>
[Test]
    public void Insert_And_Balance_Test()
    {
        // Arrange
        var rbt = new RedBlackTree<int>();
            
        // Act
        rbt.Insert(10);
        rbt.Insert(20);
        rbt.Insert(30);

        // Assert
        rbt.Root.Value.ShouldBe(20);
        rbt.Root.Color.ShouldBe(NodeColor.Black);
        ((RedBlackTreeNode<int>)rbt.Root.Left).Color.ShouldBe(NodeColor.Black);
        ((RedBlackTreeNode<int>)rbt.Root.Right).Color.ShouldBe(NodeColor.Black);
    }

        /// <summary>
    /// Delete_And_Balance_Test method.
    /// </summary>
[Test]
    public void Delete_And_Balance_Test()
    {
        // Arrange
        var rbt = new RedBlackTree<int>();
        rbt.Insert(10);
        rbt.Insert(5);
        rbt.Insert(15);
        rbt.Insert(3);
        rbt.Insert(7);
        rbt.Insert(12);
        rbt.Insert(18);

        // Act
        rbt.Delete(12);
        rbt.Delete(18);
        rbt.Delete(3);
            
        // Assert
        var foundNode = rbt.Find(12);
        foundNode.ShouldBeNull();
}
}