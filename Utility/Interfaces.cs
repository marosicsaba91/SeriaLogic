using System;
using System.Collections.Generic;

namespace SeriaLogic
{
	public interface IChanging : IChangeSourceProvider
	{
		event Action StateChanged;
		void ForceInvokeStateChange();

		void IChangeSourceProvider.GetChangeSources(HashSet<IChanging> changeSources) => changeSources.Add(this);
	}

	public interface IChangeSourceProvider
	{
		void GetChangeSources(HashSet<IChanging> changeSources);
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