using TUnit.Core;
using Shouldly;
using Aero.Core.DataStructures.Trees;

namespace Aero.DataStructures.Tests;

/// <summary>
/// Represents a class for BTreeTests.
/// </summary>
public class BTreeTests
{
        /// <summary>
    /// Insert_And_Find_Success method.
    /// </summary>
[Test]
    public void Insert_And_Find_Success()
    {
        // Arrange
        var btree = new BTree<int>(2);
        btree.Insert(10);
        btree.Insert(20);
        btree.Insert(5);
        btree.Insert(6);
        btree.Insert(12);

        // Act
        var found = btree.Find(6);

        // Assert
        found.ShouldNotBeNull();
        found.Value.ShouldBe(6);
    }

        /// <summary>
    /// Delete_And_Find_Fails method.
    /// </summary>
[Test]
    public void Delete_And_Find_Fails()
    {
        // Arrange
        var btree = new BTree<int>(2);
        btree.Insert(10);
        btree.Insert(20);
        btree.Insert(5);
        btree.Insert(6);
        btree.Insert(12);
            
        // Act
        btree.Delete(6);
        var found = btree.Find(6);

        // Assert
        found.ShouldBeNull();
}
}