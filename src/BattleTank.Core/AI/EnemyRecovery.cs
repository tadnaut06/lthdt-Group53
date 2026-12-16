using System;
using BattleTank.Core.Models;

namespace BattleTank.Core.AI;

public static class EnemyRecovery
{
    private static readonly Vec2[] Directions =
    {
        Vec2.Up,
        Vec2.Down,
        Vec2.Left,
        Vec2.Right
    };

    public static Vec2 ChooseDirection(
        Vec2 current,
        Vec2 fallback,
        bool[] clearDirs,
        Func<int, int, int> randomRange)
    {
        Vec2 chosen = fallback;
        int available = 0;

        for (int i = 0; i < Directions.Length; i++)
        {
            // Bỏ qua hướng bị chặn
            if (!clearDirs[i])
                continue;

            // Kiểm tra hướng vuông góc
            float dot = Directions[i].Dot(current);

            if (Math.Abs(dot) > 0.01f)
                continue;

            // Chọn ngẫu nhiên giữa các hướng hợp lệ
            available++;

            if (randomRange(1, available) == 1)
            {
                chosen = Directions[i];
            }
        }

        return chosen;
    }
}
