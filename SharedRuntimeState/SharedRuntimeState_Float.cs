using System.Globalization;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "FloatVariableMb")]
	public class SharedRuntimeState_Float : SharedRuntimeState<float>
	{
		[Tooltip(IToNiceString.formatTooltip)]
		[SerializeField] string format = "0.00";

		public override string ToNiceString() => Value.ToString(format, CultureInfo.InvariantCulture);
	}
}