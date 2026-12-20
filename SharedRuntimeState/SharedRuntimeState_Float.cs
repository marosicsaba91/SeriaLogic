using System.Globalization;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "FloatVariableMb")]
	public class SharedRuntimeState_Float : SharedRuntimeState<float>, IFloatCondition, IValue<int>, IValue<bool>
	{
		[Tooltip(IToNiceString.formatTooltip)]
		[SerializeField] string format = "0.00";

		public float ConditionValue => Value;

		int IValue<int>.Value
		{
			get => Mathf.RoundToInt(Value);
			set => Value = value;
		}

		bool IValue<bool>.Value
		{
			get => Value != 0;
			set => Value = value ? 1 : 0;
		}

		public override string ToNiceString() => Value.ToString(format, CultureInfo.InvariantCulture);
	}
}