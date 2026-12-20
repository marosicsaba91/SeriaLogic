using UnityEngine;
using UnityEngine.UI;

namespace SeriaLogic
{
	/// <summary>Invokes an event on each click of the Button.</summary>
	[RequireComponent(typeof(Button))]
	public class ButtonEventBinding : MonoBehaviour
	{
		[SerializeField] UniRef<IEvent> clicked;

		void Awake() => GetComponent<Button>().onClick.AddListener(() => clicked.Interface?.Invoke());
	}
}