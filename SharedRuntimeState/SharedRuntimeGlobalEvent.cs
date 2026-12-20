using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "EventSo")]
	[CreateAssetMenu(menuName = "SeriaLogic/Shared Runtime Global Event")]
	public class SharedRuntimeGlobalEvent : ScriptableObject, IEvent
	{
		public event Action OnEvent;

		public void Invoke() => OnEvent?.Invoke();
	}
}
