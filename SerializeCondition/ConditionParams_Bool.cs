using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
namespace SeriaLogic;

[Serializable]
[MovedFrom(true, sourceClassName: "BoolParameterCondition")]
public struct ConditionParams_Bool : IStateConditionParams
{
	public bool isNegated;

	public bool EvaluateState(object state) => StateConversion.As<IValue<bool>>(state) is { } s && s.Value != isNegated;

	public void Draw(Rect rect)
	{
#if UNITY_EDITOR
		if (GUI.Button(rect, isNegated ? "is FALSE" : "is TRUE"))
			isNegated = !isNegated;
#endif
	}
}