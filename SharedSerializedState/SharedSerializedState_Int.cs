using System.Globalization;
using UnityEngine;

namespace SeriaLogic
{
	public class SharedSerializedState_Int : SharedSerializedState<int>, IIntCondition
	{
		[Tooltip(IToNiceString.formatTooltip)]
		[SerializeField] string format = "0";

		public int ConditionValue => Value;

		public override string ToNiceString() => Value.ToString(format, CultureInfo.InvariantCulture);
	}
}
