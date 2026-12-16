using BattleTank.Core.AI;
using BattleTank.Core.Models;
using Xunit;

namespace BattleTank.Core.Tests;

public sealed class EnemyRecoveryTests
{
    [Fact]
    public void RecoveryPrefersLeftOverReverse()
    {
        // Arrange
        var current = Vec2.Up;
        var fallback = Vec2.Down;
        bool[] clearDirs = { false, true, true, false };

        // Act
        var result = EnemyRecovery.ChooseDirection(
            current,
            fallback,
            clearDirs,
            (min, max) => min);

        // Assert
        Assert.Equal(Vec2.Left, result);
    }

    [Fact]
    public void RecoveryPrefersRightOverReverse()
    {
        // Arrange
        var current = Vec2.Up;
        var fallback = Vec2.Down;
        bool[] clearDirs = { false, true, false, true };

        // Act
        var result = EnemyRecovery.ChooseDirection(
            current,
            fallback,
            clearDirs,
            (min, max) => min);

        // Assert
        Assert.Equal(Vec2.Right, result);
    }

    [Fact]
    public void RecoveryReversesAtDeadEnd()
    {
        // Arrange
        var current = Vec2.Up;
        var fallback = Vec2.Down;
        bool[] clearDirs = { false, true, false, false };

        // Act
        var result = EnemyRecovery.ChooseDirection(
            current,
            fallback,
            clearDirs,
            (min, max) => min);

        // Assert
        Assert.Equal(Vec2.Down, result);
    }

    [Fact]
    public void RecoveryChoosesHorizontalWhenBothSidesAreOpen()
    {
        // Arrange
        var current = Vec2.Up;
        var fallback = Vec2.Down;
        bool[] clearDirs = { false, true, true, true };

        // Act
        var first = EnemyRecovery.ChooseDirection(
            current,
            fallback,
            clearDirs,
            (min, max) => min);

        var second = EnemyRecovery.ChooseDirection(
            current,
            fallback,
            clearDirs,
            (min, max) => max);

        // Assert
        Assert.Equal(Vec2.Right, first);
        Assert.Equal(Vec2.Left, second);
    }
}