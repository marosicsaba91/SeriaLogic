#if UNITY_EDITOR
using SeriaLogic.Editor;
#endif

using System;
using System.Numerics;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic;

[Serializable]
[MovedFrom(true, sourceClassName: "FloatCondition")]
public class ConditionParams_Float : IExpressionConversion, IExpressionParams
{
	public NumericConditionOperation conditionType;
	public float valueToCompareTo;

	public bool Evaluate(float value) => conditionType.Execute(value, valueToCompareTo);
	public ExpressionValue Evaluate(object source) => StateConversion.As<IValue<float>>(source) is { } s && Evaluate(s.Value);

	public void Draw(Rect rect)
	{
#if UNITY_EDITOR
		conditionType = (NumericConditionOperation)UnityEditor.EditorGUI.Popup(
			rect.SliceOut(30, IExpressionParams.Spacing, Side.Left),
			(int)conditionType,
			NumericConditionTypeUtil.shortNames,
			GUI.skin.button);
		valueToCompareTo = UnityEditor.EditorGUI.FloatField(rect, valueToCompareTo);
#endif
	}
}

[Serializable]
[MovedFrom(true, sourceClassName: "IntCondition")]
public class ConditionParams_Int : IExpressionConversion, IExpressionParams
{
	public NumericConditionOperation conditionType;

	public int valueToCompareTo;

	public bool Evaluate(int value) => conditionType.Execute(value, valueToCompareTo);
	public ExpressionValue Evaluate(object source) => StateConversion.As<IValue<int>>(source) is { } s && Evaluate(s.Value);

	public void Draw(Rect rect)
	{
#if UNITY_EDITOR
		conditionType = (NumericConditionOperation)UnityEditor.EditorGUI.Popup(
			rect.SliceOut(30, IExpressionParams.Spacing, Side.Left),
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

public static class NumericConditionTypeUtil
{
	internal static readonly string[] shortNames = ["=", "≠", ">", "<", "≥", "≤"];
	public static bool Execute<T> (this NumericConditionOperation operation, T a, T b) where T :INumber<T>
	{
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
}