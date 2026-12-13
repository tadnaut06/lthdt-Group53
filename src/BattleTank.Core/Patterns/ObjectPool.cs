using System;
using System.Collections.Generic;

namespace BattleTank.Core.Patterns
{
	/// <summary>
	/// Generic Object Pool tái sử dụng đối tượng sinh/hủy liên tục (đạn, VFX, thực thể).
	/// </summary>
	public sealed class ObjectPool<T> where T : class
	{
		private readonly Stack<T> _available = new();
		private readonly Func<T> _factory;
		private readonly Action<T> _onRelease;

		public int PooledCount => _available.Count;
		public int ActiveCount { get; private set; }

		public ObjectPool(Func<T> factory, Action<T> onRelease = null, int initialSize = 0)
		{
			_factory = factory ?? throw new ArgumentNullException(nameof(factory));
			_onRelease = onRelease;

			for (int i = 0; i < initialSize; i++)
			{
				_available.Push(_factory());
			}
		}

		public T Acquire()
		{
			ActiveCount++;
			return _available.Count > 0 ? _available.Pop() : _factory();
		}

		public void Release(T item)
		{
			if (item == null) return;
			_onRelease?.Invoke(item);
			if (ActiveCount > 0) ActiveCount--;
			_available.Push(item);
		}

		public void Clear()
		{
			_available.Clear();
			ActiveCount = 0;
		}
	}
}
