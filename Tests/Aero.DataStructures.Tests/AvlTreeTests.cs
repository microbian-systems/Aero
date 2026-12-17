using TUnit.Core;
using Shouldly;
using Aero.Core.DataStructures.Trees;

namespace Aero.DataStructures.Tests;

/// <summary>
/// Represents a class for AvlTreeTests.
/// </summary>
public class AvlTreeTests
{
        /// <summary>
    /// Insert_And_Balance_Test method.
    /// </summary>
[Test]
    public void Insert_And_Balance_Test()
    {
        // Arrange
        var avl = new AvlTree<int>();
            
        // Act
        avl.Insert(10);
        avl.Insert(20);
        avl.Insert(30); // This should trigger a left rotation

        // Assert
        avl.Root.Value.ShouldBe(20);
        ((AvlTreeNode<int>)avl.Root.Left).Value.ShouldBe(10);
        ((AvlTreeNode<int>)avl.Root.Right).Value.ShouldBe(30);
}
}