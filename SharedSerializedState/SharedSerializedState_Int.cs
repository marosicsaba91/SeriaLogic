using System.Globalization;
using UnityEngine;

namespace SeriaLogic
{
	public class SharedSerializedState_Int : SharedSerializedState<int>
	{
		[Tooltip(IToNiceString.formatTooltip)]
		[SerializeField] string format = "0";

		public override string ToNiceString() => Value.ToString(format, CultureInfo.InvariantCulture);
	}
}
