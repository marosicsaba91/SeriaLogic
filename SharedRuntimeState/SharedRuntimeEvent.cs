using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "EventMb")]
	public class SharedRuntimeEvent : MonoBehaviour, IEvent
	{
		public event Action OnEvent;
		public void Invoke() => OnEvent?.Invoke();
	}
}
