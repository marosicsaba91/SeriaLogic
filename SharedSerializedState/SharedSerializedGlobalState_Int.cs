using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SeriaLogic
{
	[CreateAssetMenu(menuName = "SeriaLogic/Shared Serialized Global State/Int")]
	public class SharedSerializedGlobalState_Int : SharedSerializedGlobalState<int>, IIntCondition
	{
		[Tooltip(IToNiceString.formatTooltip)]
		[SerializeField] string format = "0";

		public int ConditionValue => Value;

		public override string ToNiceString() => Value.ToString(format, CultureInfo.InvariantCulture);
	}
}
