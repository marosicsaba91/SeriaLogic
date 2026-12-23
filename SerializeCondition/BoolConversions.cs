#if UNITY_EDITOR
using SeriaLogic.Editor;
using UnityEditor;
#endif
using System;
using UnityEngine;

namespace SeriaLogic;

/// <summary>A bool as one of two ints.</summary>
[Serializable]
public class BoolAsInt : IExpressionConversion, IExpressionParams
{
	public int whenTrue = 1;
	public int whenFalse = 0;

	public ExpressionValue Evaluate(object source) => ((IValue<bool>)source).Value ? whenTrue : whenFalse;

	public void Draw(Rect rect)
	{
#if UNITY_EDITOR
		float labelWidth = EditorGUIUtility.labelWidth;
		EditorGUIUtility.labelWidth = 12;
		whenTrue = EditorGUI.IntField(rect.SliceOut((rect.width - IExpressionParams.Spacing) / 2, IExpressionParams.Spacing, Side.Left), "T", whenTrue);
		whenFalse = EditorGUI.IntField(rect, "F", whenFalse);
		EditorGUIUtility.labelWidth = labelWidth;
#endif
	}
}

/// <summary>A bool as one of two floats.</summary>
[Serializable]
public class BoolAsFloat : IExpressionConversion, IExpressionParams
{
	public float whenTrue = 1;
	public float whenFalse = 0;

	public ExpressionValue Evaluate(object source) => ((IValue<bool>)source).Value ? whenTrue : whenFalse;

	public void Draw(Rect rect)
	{
#if UNITY_EDITOR
		float labelWidth = EditorGUIUtility.labelWidth;
		EditorGUIUtility.labelWidth = 12;
		whenTrue = EditorGUI.FloatField(rect.SliceOut((rect.width - IExpressionParams.Spacing) / 2, IExpressionParams.Spacing, Side.Left), "T", whenTrue);
		whenFalse = EditorGUI.FloatField(rect, "F", whenFalse);
		EditorGUIUtility.labelWidth = labelWidth;
#endif
	}
}
