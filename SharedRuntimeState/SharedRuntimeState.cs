using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "VariableMonoBehaviour")]
	public abstract class SharedRuntimeState<T> : MonoBehaviour, IValue<T>, IToNiceString
	{
		[SerializeField] string valueName;
		T _value;
		public T GetValue() => _value;
		public event Action StateChanged;
		
		public T Value
		{
			get => GetValue();
			set => SetValue(value);
		}

		public void SetValue(T value)		
		{
			if (EqualityComparer<T>.Default.Equals(_value, value)) return;
			SetValueWithForcedInvoke(value);
		}
		
		public void SetValueWithForcedInvoke(T value)
		{
			T oldValue = _value;
			_value = value;
			OnValueChanged(oldValue, _value);
			StateChanged?.Invoke();
		}

		public void ForceInvokeStateChange() => StateChanged?.Invoke();

		protected virtual void OnValueChanged(T oldValue, T newValue) { }
		public virtual string ToNiceString() => string.IsNullOrEmpty(valueName) ? name : valueName;
	}
}
