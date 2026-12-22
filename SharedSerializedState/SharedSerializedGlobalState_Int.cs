using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SeriaLogic
{
	[CreateAssetMenu(menuName = "SeriaLogic/Shared Serialized Global State/Int")]
	public class SharedSerializedGlobalState_Int : SharedSerializedGlobalState<int>
	{
		[Tooltip(IToNiceString.formatTooltip)]
		[SerializeField] string format = "0";

		public override string ToNiceString() => Value.ToString(format, CultureInfo.InvariantCulture);
	}
}
