using BattleTank.Core.AI;
using BattleTank.Core.Models;
using Xunit;

namespace BattleTank.Core.Tests;

public sealed class PlayerChaserTests
{
    [Fact]
    public void PlayerChaserChasesPlayerAt219Pixels()
    {
        var ai = new PlayerChaserAI();
        var self = Vec2.Zero;
        var player = new Vec2(219, 0);
        var basePos = new Vec2(-300, 0);
        bool[] clearDirs = { true, true, true, true };

        var direction = ai.ChooseDirection(
            self, Vec2.Up, player, basePos, clearDirs, 0f);

        Assert.Equal(Vec2.Right, direction);
    }

    [Fact]
    public void PlayerChaserChasesPlayerAt220Pixels()
    {
        var ai = new PlayerChaserAI();
        var self = Vec2.Zero;
        var player = new Vec2(220, 0);
        var basePos = new Vec2(-300, 0);
        bool[] clearDirs = { true, true, true, true };

        var direction = ai.ChooseDirection(
            self, Vec2.Up, player, basePos, clearDirs, 0f);

        Assert.Equal(Vec2.Right, direction);
    }

    [Fact]
    public void PlayerChaserReturnsToBaseAt221Pixels()
    {
        var ai = new PlayerChaserAI();
        var self = Vec2.Zero;
        var player = new Vec2(221, 0);
        var basePos = new Vec2(-300, 0);
        bool[] clearDirs = { true, true, true, true };

        var direction = ai.ChooseDirection(
            self, Vec2.Up, player, basePos, clearDirs, 0f);

        Assert.Equal(Vec2.Left, direction);
    }

    [Fact]
    public void PlayerChaserReturnsToBaseWhenPlayerIsMissing()
    {
        var ai = new PlayerChaserAI();
        var self = Vec2.Zero;
        var basePos = new Vec2(-300, 0);
        bool[] clearDirs = { true, true, true, true };

        var direction = ai.ChooseDirection(
            self, Vec2.Up, null, basePos, clearDirs, 0f);

        Assert.Equal(Vec2.Left, direction);
    }

    [Fact]
    public void PlayerChaserChoosesOnlyAvailableDirection()
    {
        var ai = new PlayerChaserAI();
        var self = Vec2.Zero;
        var player = new Vec2(100, 0);
        var basePos = new Vec2(-300, 0);
        bool[] clearDirs = { false, true, false, false };

        var direction = ai.ChooseDirection(
            self, Vec2.Up, player, basePos, clearDirs, 0f);

        Assert.Equal(Vec2.Down, direction);
    }

}
