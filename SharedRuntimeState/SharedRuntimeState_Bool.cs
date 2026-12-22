using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "BoolVariableMb")]
	public class SharedRuntimeState_Bool : SharedRuntimeState<bool>, IParameterizedCondition<ConditionParams_Bool>, IValue<int>, IValue<float>
	{
		public bool EvaluateCondition(ConditionParams_Bool parameters) => parameters.isNegated ? !Value : Value;

		int IValue<int>.Value
		{
			get => Value ? 1 : 0;
			set => Value = value != 0;
		}

		float IValue<float>.Value
		{
			get => Value ? 1f : 0f;
			set => Value = value != 0;
		}

		public override string ToNiceString() => Value ? "True" : "False";
	}
}