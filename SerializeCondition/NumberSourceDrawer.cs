#if UNITY_EDITOR
using System;
using System.Globalization;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEditor;

namespace SeriaLogic.Editor;

[NoAutoStaticsCleanup]
[CustomPropertyDrawer(typeof(IntSource))]
[CustomPropertyDrawer(typeof(FloatSource))]
class NumberSourceDrawer : ExpressionSourceDrawer
{
	// In the order of ArithmeticOperation. The slash is U+2215, as a popup makes a submenu of the usual one.
	static readonly string[] _operationNames = ["+", "-", "*", "\u2215", "%", "^"];

	static GUIContent EvaluationIcon => field ??= new("▶︎", null, "Evaluate expression.");
	static GUIContent EvaluationFullContent => field ??= new("▶︎ Not evaluated", null, "Click to evaluate.");

	protected override string ItemsName => nameof(IntSource.items);
	protected override string ItemsLabel => "inner values";
	protected override Type ProviderType => typeof(INumberExpressionItem);
	protected override float ThinEvaluateButtonWidth => 50f;

	protected override bool DrawConstant(Rect rect, SerializedProperty constant)
	{
		EditorGUI.BeginChangeCheck();
		double value = EditorGUI.DoubleField(rect, constant.doubleValue);
		if (!EditorGUI.EndChangeCheck()) return false;
		constant.doubleValue = value;
		return true;
	}

	protected override bool ResetConstant(SerializedProperty constant)
	{
		if (constant.doubleValue == 0) return false;
		constant.doubleValue = 0;
		return true;
	}

	protected override bool DrawOperation(Rect rect, SerializedProperty operation)
	{
		int selected = EditorGUI.Popup(rect, operation.enumValueIndex, _operationNames, GUI.skin.button);
		if (selected == operation.enumValueIndex) return false;
		operation.enumValueIndex = selected;
		return true;
	}

	protected override GUIContent GetEvaluationContent(ExpressionSource source, bool thin)
	{
		if (!source.HasEvaluated) return thin ? EvaluationIcon : EvaluationFullContent;
		string result = ((IFormattable)source.BoxedResult).ToString(null, CultureInfo.InvariantCulture);
		return new("= " + result, $"Evaluated to {result}. Click to remove result.");
	}

	protected override string GetItemResult(ExpressionSource source, int index)
	{
		NumberExpressionItem[] items = source is IntSource intSource ? intSource.items : ((FloatSource)source).items;
		return items[index].LastEvaluationResult?.ToString();
	}

	protected override bool TryGetParameterType(Type providerType, out Type parameterType)
	{
		parameterType = providerType.GenericArgumentsOf(typeof(INumberExpressionItem<>)).FirstOrDefault();
		return parameterType != null || IsNumberState(providerType);
	}

	internal static bool IsNumberState(Type type) =>
		StateConversion.Accepted(typeof(IValue<float>)).Any(state => state.IsAssignableFrom(type));
}
#endif