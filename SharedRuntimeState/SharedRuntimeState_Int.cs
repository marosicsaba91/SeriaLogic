using System.Globalization;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "IntVariableMb")]
	public class SharedRuntimeState_Int : SharedRuntimeState<int>, IIntCondition, IValue<bool>, IValue<float>
	{
		[Tooltip(IToNiceString.formatTooltip)]
		[SerializeField] string format = "0";

		public int ConditionValue => Value;

		bool IValue<bool>.Value
		{
			get => Value != 0;
			set => Value = value ? 1 : 0;
		}

		float IValue<float>.Value
		{
			get => Value;
			set => Value = Mathf.RoundToInt(value);
		}

		public override string ToNiceString() => Value.ToString(format, CultureInfo.InvariantCulture);
	}
}