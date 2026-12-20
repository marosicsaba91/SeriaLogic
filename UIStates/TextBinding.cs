using UnityEngine;
using UnityEngine.UI;

namespace SeriaLogic
{
	/// <summary>Shows any IToNiceString in the Text (numbers in their format), again whenever it changes if it is IChanging.</summary>
	[RequireComponent(typeof(Text))]
	public class TextBinding : MonoBehaviour
	{
		[SerializeField] UniRef<IToNiceString> state;
		Text text;

		void Awake()
		{
			text = GetComponent<Text>();
			Show();
			if (state.Interface is IChanging changing) changing.StateChanged += Show;
		}

		void OnDestroy()
		{
			if (state.HasValue() && state.Interface is IChanging changing) changing.StateChanged -= Show;
		}

		void Show() => text.text = state.HasValue() ? state.Interface.ToNiceString() : "";
	}
}