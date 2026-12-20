#if UNITY_EDITOR
using SeriaLogic.Editor;
#endif
using System;
using UnityEngine;

namespace SeriaLogic
{
	public interface IFloatCondition : IParameterizedCondition<FloatCondition>
	{
		bool IParameterizedCondition<FloatCondition>.EvaluateCondition(FloatCondition condition)
		{
			float a = ConditionValue;
			float b = condition.valueToCompareTo;
			NumericConditionOperation operation = condition.conditionType;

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

	public interface IIntCondition : IParameterizedCondition<IntCondition>
	{
		bool IParameterizedCondition<IntCondition>.EvaluateCondition(IntCondition condition)
		{
			int a = ConditionValue;
			int b = condition.valueToCompareTo;
			NumericConditionOperation operation = condition.conditionType;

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

	[Serializable]
	public struct FloatCondition : IInlineDrawable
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

		public float MaxWidth() => 100;
		public float MinWidth() => 70;
	}

	[Serializable]
	public struct IntCondition : IInlineDrawable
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

		public float MaxWidth() => 100;
		public float MinWidth() => 70;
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
}
