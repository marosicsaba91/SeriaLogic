using System.Globalization;
using UnityEngine;

namespace SeriaLogic
{
	public class SharedSerializedState_Float : SharedSerializedState<float>, IFloatCondition
	{
		[Tooltip(IToNiceString.formatTooltip)]
		[SerializeField] string format = "0.00";

		public float ConditionValue => Value;

		public override string ToNiceString() => Value.ToString(format, CultureInfo.InvariantCulture);
	}
}
