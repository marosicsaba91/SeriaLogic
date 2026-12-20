using UnityEngine;

namespace SeriaLogic
{
	public abstract class SharedSerializedState<T> : MonoBehaviour, IToNiceString where T : unmanaged
	{
		[SerializeField] T value;

		public T Value => GetValue();
		public T GetValue() => value;
		public virtual string ToNiceString() => name;
	}
}
