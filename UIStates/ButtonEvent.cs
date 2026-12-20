using System;
using UnityEngine;
using UnityEngine.UI;

namespace SeriaLogic
{
	/// <summary>The Button as an event, with no event object in between: each click invokes it. Also IChanging (StateChanged on each invoke).</summary>
	[RequireComponent(typeof(Button))]
	public class ButtonEvent : MonoBehaviour, IEvent, IChanging
	{
		public event Action OnEvent;
		public event Action StateChanged;

		void Awake() => GetComponent<Button>().onClick.AddListener(Invoke);

		public void Invoke()
		{
			OnEvent?.Invoke();
			StateChanged?.Invoke();
		}

		public void ForceInvokeStateChange() => StateChanged?.Invoke();
	}
}