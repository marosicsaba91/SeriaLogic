using System;
using System.Collections.Generic;

namespace SeriaLogic
{
	public interface IChanging : IChangingObjectProvider
	{
		event Action StateChanged;
		void ForceInvokeStateChange();

		void IChangingObjectProvider.CollectChangingObjects(HashSet<IChanging> changingObjects) => changingObjects.Add(this);
	}

	public interface IChangingObjectProvider
	{
		void CollectChangingObjects(HashSet<IChanging> changingObjects);
	}

	public interface IToNiceString
	{
		public const string formatTooltip = "The .NET numeric format used by ToNiceString(), with invariant culture. Examples: \"0\", \"0.00\", or \"#,##0\".";
		string ToNiceString();
	}
	
	public interface IValue<T> : IChanging
	{
		T Value { get; set; }
	}
	
	public interface IEventInvokable
	{
		void Invoke();
	}

	public interface IEventSubscribable
	{
		event Action OnEvent;
	}
	
	public interface IEnum
	{
		IReadOnlyList<string> EnumNames { get; }
		int EnumIndex { get; set; }
	}

	public interface IEvent : IEventSubscribable, IEventInvokable { }
}