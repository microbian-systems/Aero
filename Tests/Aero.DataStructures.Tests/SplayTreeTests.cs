using TUnit.Core;
using Shouldly;
using Aero.Core.DataStructures.Trees;

namespace Aero.DataStructures.Tests;

/// <summary>
/// Represents a class for SplayTreeTests.
/// </summary>
public class SplayTreeTests
{
        /// <summary>
    /// Insert_And_Splay_Test method.
    /// </summary>
[Test]
    public void Insert_And_Splay_Test()
    {
        // Arrange
        var splay = new SplayTree<int>();
        splay.Insert(100);
        splay.Insert(50);
        splay.Insert(200);
        splay.Insert(40);
        splay.Insert(30);
        splay.Insert(20);
            
        // Act
        splay.Find(20); // Splay 20 to the root

        // Assert
        splay.Root.Value.ShouldBe(20);
}
}