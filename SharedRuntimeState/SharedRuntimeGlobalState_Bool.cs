using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic;


[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "BoolVariableSo")]
[CreateAssetMenu(menuName = "SeriaLogic/Shared Runtime Global State/Bool")]
public class SharedRuntimeGlobalState_Bool : SharedRuntimeGlobalState<bool>, IParameterizedCondition<ConditionParams_Bool>, IValue<int>, IValue<float>
{
	int _value1;
	float _value2;
	public bool EvaluateCondition(ConditionParams_Bool parameters) => parameters.isNegated ? !Value : Value;

	public override string ToNiceString() => Value ? "True" : "False";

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


}