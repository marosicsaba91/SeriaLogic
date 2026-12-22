using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
namespace SeriaLogic;

[Serializable]
[MovedFrom(true, sourceClassName: "BoolParameterCondition")]
public class ConditionParams_Bool : IConditionParams
{
	public bool isNegated;

	public bool Evaluate(object source) => StateConversion.As<IValue<bool>>(source) is { } s && s.Value != isNegated;

	public void Draw(Rect rect)
	{
#if UNITY_EDITOR
		if (GUI.Button(rect, isNegated ? "is FALSE" : "is TRUE"))
			isNegated = !isNegated;
#endif
	}
}