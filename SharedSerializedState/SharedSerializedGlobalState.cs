using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "SettingSo")]
	public abstract class SharedSerializedGlobalState<T> : ScriptableObject, IToNiceString where T : unmanaged
	{
		[SerializeField]T value;
		
		public T Value => GetValue();
		public T GetValue() => value;
		public virtual string ToNiceString() => name;
	}
}
