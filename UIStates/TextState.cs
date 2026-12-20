using System;
using UnityEngine;
using UnityEngine.UI;

namespace SeriaLogic
{
	/// <summary>The Text as a string state, with no state object in between: setting Value shows it.</summary>
	[RequireComponent(typeof(Text))]
	public class TextState : MonoBehaviour, IValue<string>, IToNiceString
	{
		public bool debugLogChanged;

		Text _text;

		public event Action StateChanged;

		Text Text => _text ? _text : _text = GetComponent<Text>();

		public string Value
		{
			get => Text.text;
			set
			{
				if (Text.text != value) SetValueWithForcedInvoke(value);
			}
		}

		public void SetValueWithForcedInvoke(string value)
		{
			string old = Text.text;
			Text.text = value;
			if (debugLogChanged) Debug.Log($"{name} changed from {old} to {value}", this);
			StateChanged?.Invoke();
		}

		public void ForceInvokeStateChange() => StateChanged?.Invoke();

		public string ToNiceString() => Value;
	}
}