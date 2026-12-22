using System.Globalization;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "FloatVariableSo")]
	[CreateAssetMenu(menuName = "SeriaLogic/Shared Runtime Global State/Float")]
	public class SharedRuntimeGlobalState_Float : SharedRuntimeGlobalState<float>
	{
		[Tooltip(IToNiceString.formatTooltip)]
		[SerializeField] string format = "0.00";

		public override string ToNiceString() => Value.ToString(format, CultureInfo.InvariantCulture);
	}
}