using System;
using System.Collections.Generic;

namespace BattleTank.Core.Rules;

public static class GridConnectivity
{
	// Flood-fill each component once. Ties keep the first region in row-major order.
	public static bool[] LargestRegion(int width, bool[] open)
	{
		ArgumentNullException.ThrowIfNull(open);
		if (width <= 0 || open.Length % width != 0) throw new ArgumentOutOfRangeException(nameof(width));
		var visited = new bool[open.Length];
		var largest = new List<int>();
		var queue = new Queue<int>();
		void Visit(int cell)
		{
			if (cell < 0 || cell >= open.Length || visited[cell] || !open[cell]) return;
			visited[cell] = true;
			queue.Enqueue(cell);
		}
		for (int i = 0; i < open.Length; i++)
		{
			if (visited[i] || !open[i]) continue;
			var area = new List<int>();
			Visit(i);
			while (queue.TryDequeue(out int cell))
			{
				area.Add(cell);
				if (cell % width > 0) Visit(cell - 1);
				if (cell % width < width - 1) Visit(cell + 1);
				Visit(cell - width);
				Visit(cell + width);
			}
			if (area.Count > largest.Count) largest = area;
		}
		Array.Clear(visited);
		foreach (int cell in largest) visited[cell] = true;
		return visited;
	}
}
