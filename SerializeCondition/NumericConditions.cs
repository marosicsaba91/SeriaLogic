using System;
using System.Numerics;

namespace SeriaLogic;

public interface IFloatCondition : IParameterizedCondition<ConditionParams_Float>
{
	bool IParameterizedCondition<ConditionParams_Float>.EvaluateCondition(ConditionParams_Float parameters)
	{
		float a = ConditionValue;
		float b = parameters.valueToCompareTo;
		NumericConditionOperation operation = parameters.conditionType;

		return operation.Execute(a, b);
	}

	float ConditionValue { get; }
}

public interface IIntCondition : IParameterizedCondition<ConditionParams_Int>
{
	bool IParameterizedCondition<ConditionParams_Int>.EvaluateCondition(ConditionParams_Int parameters)
	{
		int a = ConditionValue;
		int b = parameters.valueToCompareTo;
		NumericConditionOperation operation = parameters.conditionType;
		return operation.Execute(a, b);
	}

	int ConditionValue { get; }
}