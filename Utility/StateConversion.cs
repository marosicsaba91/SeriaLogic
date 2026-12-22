using System;
using System.Runtime.CompilerServices;
using Unity.Scripting.LifecycleManagement;

namespace SeriaLogic;

/// <summary>
/// The one place where int, float and bool states stand in for each other, silently: float to int truncates like a C#
/// cast, a number is true when it isn't 0, a bool is 1 or 0. Enum states are not converted.
/// </summary>
[NoAutoStaticsCleanup]
public static class StateConversion
{
	static readonly Type[] _convertible = { typeof(IValue<float>), typeof(IValue<int>), typeof(IValue<bool>) };

	// One view per converted object, kept as long as the object lives.
	static readonly ConditionalWeakTable<object, View> _views = new();

	/// <summary>The types an object can have to be used as a <paramref name="need"/>.</summary>
	public static Type[] Accepted(Type need) => Array.IndexOf(_convertible, need) >= 0 ? _convertible : new[] { need };

	/// <summary><paramref name="obj"/> itself if it is a T, a converting view if both are int, float or bool states, or null.</summary>
	public static T As<T>(object obj) where T : class => obj as T ?? As(obj, typeof(T)) as T;

	public static object As(object obj, Type need)
	{
		if (need.IsInstanceOfType(obj)) return obj;
		return obj is IValue<float> or IValue<int> or IValue<bool> && Array.IndexOf(_convertible, need) >= 0
			? _views.GetValue(obj, source => new((IChanging)source))
			: null;
	}

	sealed class View(IChanging source) : IValue<int>, IValue<float>, IValue<bool>, IToNiceString
	{
		// A double holds every int and float exactly. Of several state types the widest wins.
		double Number
		{
			get => source switch
			{
				IValue<float> f => f.Value,
				IValue<int> i => i.Value,
				_ => ((IValue<bool>)source).Value ? 1 : 0
			};
			set
			{
				if (source is IValue<float> f) f.Value = (float)value;
				else if (source is IValue<int> i) i.Value = (int)value;
				else ((IValue<bool>)source).Value = value != 0;
			}
		}

		int IValue<int>.Value { get => (int)Number; set => Number = value; }
		float IValue<float>.Value { get => (float)Number; set => Number = value; }
		bool IValue<bool>.Value { get => Number != 0; set => Number = value ? 1 : 0; }

		public event Action StateChanged
		{
			add => source.StateChanged += value;
			remove => source.StateChanged -= value;
		}

		public void ForceInvokeStateChange() => source.ForceInvokeStateChange();
		public string ToNiceString() => source is IToNiceString nice ? nice.ToNiceString() : ((float)Number).ToString();
		public override string ToString() => source.ToString();
	}
}
