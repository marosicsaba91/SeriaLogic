namespace SeriaLogic;

public interface IFloatCondition : IParameterizedCondition<ConditionParams_Float>
{
	bool IParameterizedCondition<ConditionParams_Float>.EvaluateCondition(ConditionParams_Float parameters) => parameters.Evaluate(ConditionValue);

	float ConditionValue { get; }
}

public interface IIntCondition : IParameterizedCondition<ConditionParams_Int>
{
	bool IParameterizedCondition<ConditionParams_Int>.EvaluateCondition(ConditionParams_Int parameters) => parameters.Evaluate(ConditionValue);

	int ConditionValue { get; }
}
