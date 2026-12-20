using System;
using System.Collections.Generic;

namespace SeriaLogic
{
	public interface IChanging
	{
		event Action Changed;

		/// <summary>Raises Changed now, even if nothing changed.</summary>
		void ForceInvoke();
	}

	public interface IChangeSourceProvider
	{
		public void GetChangeSources(HashSet<IChanging> changeSources);
	}

	public interface IToNiceString
	{
		public const string formatTooltip = "The .NET numeric format used by ToNiceString(), with invariant culture. Examples: \"0\", \"0.00\", or \"#,##0\".";
		string ToNiceString();
	}
	
	public interface IValue<T> : IChanging where T : unmanaged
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

	public interface IEvent : IEventSubscribable, IEventInvokable { }
}