using System;

namespace SeriaLogic;

public interface IFloatCondition : IParameterizedCondition<ConditionParams_Float>
{
	bool IParameterizedCondition<ConditionParams_Float>.EvaluateCondition(ConditionParams_Float parameters)
	{
		float a = ConditionValue;
		float b = parameters.valueToCompareTo;
		NumericConditionOperation operation = parameters.conditionType;

		return operation switch
		{
			NumericConditionOperation.EqualTo => a == b,
			NumericConditionOperation.NotEqualTo => a != b,
			NumericConditionOperation.GreaterThan => a > b,
			NumericConditionOperation.LessThan => a < b,
			NumericConditionOperation.GreaterThanOrEqualTo => a >= b,
			NumericConditionOperation.LessThanOrEqualTo => a <= b,
			_ => throw new ArgumentOutOfRangeException(nameof(operation), operation, null)
		};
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

		return operation switch
		{
			NumericConditionOperation.EqualTo => a == b,
			NumericConditionOperation.NotEqualTo => a != b,
			NumericConditionOperation.GreaterThan => a > b,
			NumericConditionOperation.LessThan => a < b,
			NumericConditionOperation.GreaterThanOrEqualTo => a >= b,
			NumericConditionOperation.LessThanOrEqualTo => a <= b,
			_ => throw new ArgumentOutOfRangeException(nameof(operation), operation, null)
		};
	}

	int ConditionValue { get; }
}
