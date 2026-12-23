using System;
using UnityEngine.Scripting.APIUpdating;
namespace SeriaLogic;

/// <summary>A bool as itself.</summary>
[Serializable]
[MovedFrom(true, sourceClassName: "BoolParameterCondition")]
public class ConditionParams_Bool : IExpressionConversion
{
	/// <summary>Only in rows saved before the Not function. The Inspector turns it into one.</summary>
	public bool isNegated;

	public ExpressionValue Evaluate(object source) => StateConversion.As<IValue<bool>>(source) is { } s && s.Value != isNegated;
}
