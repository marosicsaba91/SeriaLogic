using System.Collections.Generic;

namespace SeriaLogic
{
	public class SharedSerializedState_Bool : SharedSerializedState<bool>, IParameterizedCondition<ConditionParams_Bool>
	{
		public bool EvaluateCondition(ConditionParams_Bool parameters) => parameters.isNegated ? !Value : Value;
		public override string ToNiceString() => Value ? "True" : "False";
	}
}
