using UnityEngine;
using UnityEngine.UI;

namespace SeriaLogic
{
	/// <summary>Keeps the Toggle and a bool state in sync, both ways.</summary>
	[RequireComponent(typeof(Toggle))]
	public class ToggleBinding : MonoBehaviour
	{
		[SerializeField] UniRef<IValue<bool>> state;
		Toggle toggle;

		void Awake()
		{
			toggle = GetComponent<Toggle>();
			state.Interface.Value = toggle.isOn;
			toggle.onValueChanged.AddListener(on => state.Interface.Value = on);
			state.Interface.StateChanged += Show;
		}

		void OnDestroy()
		{
			if (state.HasValue()) state.Interface.StateChanged -= Show;
		}

		void Show() => toggle.SetIsOnWithoutNotify(state.Interface.Value);
	}
}