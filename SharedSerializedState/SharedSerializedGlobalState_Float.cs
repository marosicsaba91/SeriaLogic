using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SeriaLogic
{
	[CreateAssetMenu(menuName = "SeriaLogic/Shared Serialized Global State/Float")]
	public class SharedSerializedGlobalState_Float : SharedSerializedGlobalState<float>
	{
		[Tooltip(IToNiceString.formatTooltip)]
		[SerializeField] string format = "0.00";

		public override string ToNiceString() => Value.ToString(format, CultureInfo.InvariantCulture);
	}
}
