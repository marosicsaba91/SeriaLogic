using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "VariableScriptableObject")]
	public abstract class SharedRuntimeGlobalState<T> : ScriptableObject, IValue<T>, IToNiceString
	{
		public bool debugLogChanged;

		T _value;

		public T Value
		{
			get => GetValue();
			set => SetValue(value);
		}

		public T GetValue() => _value;
		public void SetValue(T value)
		{
			if (EqualityComparer<T>.Default.Equals(_value, value)) return;
			SetValueWithForcedInvoke(value);
		}

		public event Action StateChanged;

		public void SetValueWithForcedInvoke(T value)
		{
			T oldValue = _value;
			_value = value;
			if (debugLogChanged) Debug.Log($"{name} changed from {oldValue} to {_value}", this);
			StateChanged?.Invoke(); 
		}

		public void ForceInvokeStateChange() => StateChanged?.Invoke();

		public virtual string ToNiceString() => name;
	}
}
