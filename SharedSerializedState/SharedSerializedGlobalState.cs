using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	/// <summary>A value set in the Inspector. Code can only read it: setting it through IValue logs an error and changes nothing.</summary>
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "SettingSo")]
	public abstract class SharedSerializedGlobalState<T> : ScriptableObject, IValue<T>, IToNiceString where T : unmanaged
	{
		[SerializeField]T value;
		
		public T Value => GetValue();
		public T GetValue() => value;

		T IValue<T>.Value
		{
			get => GetValue();
			set => Debug.LogError($"{name} is a read-only {GetType().Name}, it can't be set to {value}", this);
		}

		public event Action StateChanged;
		public void ForceInvokeStateChange() => StateChanged?.Invoke();

		public virtual string ToNiceString() => name;
	}
}
