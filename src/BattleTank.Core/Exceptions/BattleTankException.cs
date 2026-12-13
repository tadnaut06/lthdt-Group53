using System;

namespace BattleTank.Core.Exceptions
{
	public class BattleTankException : Exception
	{
		public BattleTankException(string message) : base(message) { }
		public BattleTankException(string message, Exception inner) : base(message, inner) { }
	}

	public class SaveCorruptedException : BattleTankException
	{
		public SaveCorruptedException(string message) : base(message) { }
		public SaveCorruptedException(string message, Exception inner) : base(message, inner) { }
	}

	public class InvalidLevelDataException : BattleTankException
	{
		public InvalidLevelDataException(string message) : base(message) { }
		public InvalidLevelDataException(string message, Exception inner) : base(message, inner) { }
	}

	public class InvalidGameStateException : BattleTankException
	{
		public InvalidGameStateException(string message) : base(message) { }
	}
}
