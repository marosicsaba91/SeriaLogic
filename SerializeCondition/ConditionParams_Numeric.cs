#if UNITY_EDITOR
using SeriaLogic.Editor;
#endif

using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic;

[Serializable]
[MovedFrom(true, sourceClassName: "FloatCondition")]
public struct ConditionParams_Float : IConditionParams
{
	public NumericConditionOperation conditionType;
	public float valueToCompareTo;

	public void Draw(Rect rect)
	{
#if UNITY_EDITOR
		conditionType = (NumericConditionOperation)UnityEditor.EditorGUI.Popup(
			rect.SliceOut(30, Side.Left),
			(int)conditionType,
			NumericConditionTypeUtil.shortNames,
			GUI.skin.button);
		valueToCompareTo = UnityEditor.EditorGUI.FloatField(rect, valueToCompareTo);
#endif
	}
}

[Serializable]
[MovedFrom(true, sourceClassName: "IntCondition")]
public struct ConditionParams_Int : IConditionParams
{
	public NumericConditionOperation conditionType;

	public int valueToCompareTo;

	public void Draw(Rect rect)
	{
#if UNITY_EDITOR
		conditionType = (NumericConditionOperation)UnityEditor.EditorGUI.Popup(
			rect.SliceOut(30, Side.Left),
			(int)conditionType,
			NumericConditionTypeUtil.shortNames,
			GUI.skin.button);
		valueToCompareTo = UnityEditor.EditorGUI.IntField(rect, valueToCompareTo);
#endif
	}
}

public enum NumericConditionOperation
{
	EqualTo,
	NotEqualTo,
	GreaterThan,
	LessThan,
	GreaterThanOrEqualTo,
	LessThanOrEqualTo
}

static class NumericConditionTypeUtil
{
	internal static readonly string[] shortNames = { "=", "≠", ">", "<", "≥", "≤" };
}