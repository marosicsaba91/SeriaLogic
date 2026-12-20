using System.Collections.Generic;

namespace SeriaLogic
{
	public class SharedSerializedState_Bool : SharedSerializedState<bool>, IParameterizedCondition<BoolParameterCondition>
	{
		public bool EvaluateCondition(BoolParameterCondition parameters) => parameters.isNegated ? !Value : Value;
		public override string ToNiceString() => Value ? "True" : "False";
	}
}
