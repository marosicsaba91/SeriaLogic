using System.Globalization;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "IntVariableMb")]
	public class SharedRuntimeState_Int : SharedRuntimeState<int>
	{
		[Tooltip(IToNiceString.formatTooltip)]
		[SerializeField] string format = "0";

		public override string ToNiceString() => Value.ToString(format, CultureInfo.InvariantCulture);
	}
}