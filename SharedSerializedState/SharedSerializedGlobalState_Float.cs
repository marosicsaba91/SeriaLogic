using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SeriaLogic
{
	[CreateAssetMenu(menuName = "SeriaLogic/Shared Serialized Global State/Float")]
	public class SharedSerializedGlobalState_Float : SharedSerializedGlobalState<float>, IFloatCondition
	{
		[Tooltip(IToNiceString.formatTooltip)]
		[SerializeField] string format = "0.00";

		public float ConditionValue => Value;

		public override string ToNiceString() => Value.ToString(format, CultureInfo.InvariantCulture);
	}
}
