using UnityEngine;
using UnityEngine.UI;

namespace SeriaLogic
{
	/// <summary>Keeps the Slider and a float state in sync, both ways.</summary>
	[RequireComponent(typeof(Slider))]
	public class SliderBinding : MonoBehaviour
	{
		[SerializeField] UniRef<IValue<float>> state;
		Slider _slider;

		void Awake()
		{
			_slider = GetComponent<Slider>();
			state.Interface.Value = _slider.value;
			_slider.onValueChanged.AddListener(v => state.Interface.Value = v);
			state.Interface.StateChanged += Show;
		}

		void OnDestroy()
		{
			if (state.HasValue()) state.Interface.StateChanged -= Show;
		}

		void Show() => _slider.SetValueWithoutNotify(state.Interface.Value);
	}
}