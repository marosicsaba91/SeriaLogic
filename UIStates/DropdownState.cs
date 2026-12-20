using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SeriaLogic
{
	/// <summary>The Dropdown as an int state: the index of the selected option.</summary>
	[RequireComponent(typeof(Dropdown))]
	public class DropdownState : ControlState<Dropdown, int>
	{
		public override string ToNiceString()
		{
			int index = Value;
			return index >= 0 && index < Control.options.Count ? Control.options[index].text : index.ToString();
		}

		protected override int Read(Dropdown control) => control.value;

		protected override void Write(Dropdown control, int value, bool notify)
		{
			if (notify) control.value = value;
			else control.SetValueWithoutNotify(value);
		}

		protected override UnityEvent<int> Changed(Dropdown control) => control.onValueChanged;
	}
}