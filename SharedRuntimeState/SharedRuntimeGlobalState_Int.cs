using System.Globalization;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "IntVariableSo")]
	[CreateAssetMenu(menuName = "SeriaLogic/Shared Runtime Global State/Int")]
	public class SharedRuntimeGlobalState_Int : SharedRuntimeGlobalState<int>
	{
		[Tooltip(IToNiceString.formatTooltip)]
		[SerializeField] string format = "0";

		public override string ToNiceString() => Value.ToString(format, CultureInfo.InvariantCulture);
	}
}