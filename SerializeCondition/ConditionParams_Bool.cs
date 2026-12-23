using System;
using UnityEngine.Scripting.APIUpdating;
namespace SeriaLogic;

/// <summary>A bool as itself or negated. The type button of the row shows which.</summary>
[Serializable]
[MovedFrom(true, sourceClassName: "BoolParameterCondition")]
public class ConditionParams_Bool : IExpressionConversion
{
	public bool isNegated;

	public ExpressionValue Evaluate(object source) => StateConversion.As<IValue<bool>>(source) is { } s && s.Value != isNegated;
}
