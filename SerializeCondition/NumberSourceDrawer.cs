#if UNITY_EDITOR
using System;
using System.Collections.Generic;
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
	// Both are in the order of ArithmeticOperation. The menu has a U+2215 and a U+FF06, as it could take the usual ones for commands.
	static GUIContent[] OperationContents => field ??=
		[new("+"), new("-"), new("*"), new("/"), new("%"), new("^"), AndContent, OrContent, new(",")];

	static readonly string[] _operationMenuNames =
	[
		"+   Add", "-   Subtract", "*   Multiply", "∕   Divide", "%   Modulo", "^   Power",
		"＆   And", "|   Or", ",   Next value"
	];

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

	protected override bool DrawOperation(ExpressionSource source, int index, Rect rect, SerializedProperty operation)
	{
		int current = operation.enumValueIndex;
		bool canHaveComma = IsInsideMultiValueFunction(GetItems(source), index);

		Color originalColor = GUI.color;
		if (current == (int)ArithmeticOperation.Comma && !canHaveComma) GUI.color = errorRed;
		if (GUI.Button(rect, OperationContents[current], OperationStyle))
		{
			GenericMenu menu = new();
			for (int i = 0; i < _operationMenuNames.Length; i++)
			{
				if (i == (int)ArithmeticOperation.Comma && !canHaveComma) continue;
				int selected = i;
				menu.AddItem(new(_operationMenuNames[i]), i == current, FromMenu(() => operation.enumValueIndex = selected));
			}
			menu.DropDown(rect);
		}
		GUI.color = originalColor;
		return false;
	}

	/// <summary>Whether the operator after the row is directly in the bracket of a function that takes more values.</summary>
	static bool IsInsideMultiValueFunction(NumberExpressionItem[] items, int index)
	{
		Stack<NumberFunction> open = new();
		for (int i = 0; i <= index; i++)
		{
			for (int b = 0; b < items[i].startBrackets; b++) open.Push(items[i].GetStartFunction(b));
			for (int b = 0; b < items[i].endBrackets; b++) open.TryPop(out _);
		}
		return open.TryPeek(out NumberFunction function) &&
			function is NumberFunction.Min or NumberFunction.Max or NumberFunction.Select;
	}

	protected override bool HasFunctions => true;

	protected override string GetBracketLabel(SerializedProperty element, int bracket)
	{
		SerializedProperty functions = GetFunctions(element);
		return GetLabel(bracket < functions.arraySize
			? (NumberFunction)functions.GetArrayElementAtIndex(bracket).enumValueIndex
			: NumberFunction.None);
	}

	static string GetLabel(NumberFunction function) => function == NumberFunction.None ? "(" : function + "(";

	protected override void ShowBracketMenu(SerializedProperty element, int bracket)
	{
		string current = bracket < 0 ? null : GetBracketLabel(element, bracket);
		GenericMenu menu = new();
		foreach (NumberFunction function in EnumMetadata<NumberFunction>.values)
		{
			if (function is NumberFunction.Abs or NumberFunction.Min) menu.AddSeparator("");
			string label = GetLabel(function);
			menu.AddItem(new(label), label == current, FromMenu(() =>
			{
				if (bracket < 0) AddStartBracket(element);
				MatchStartBrackets(element).GetArrayElementAtIndex(Mathf.Max(0, bracket)).enumValueIndex = (int)function;
			}));
		}
		menu.ShowAsContext();
	}

	protected override void AddStartBracket(SerializedProperty element)
	{
		SerializedProperty functions = MatchStartBrackets(element);
		base.AddStartBracket(element);
		functions.InsertArrayElementAtIndex(0);
		functions.GetArrayElementAtIndex(0).enumValueIndex = (int)NumberFunction.None;
	}

	protected override void RemoveStartBracket(SerializedProperty element, int bracket)
	{
		MatchStartBrackets(element).DeleteArrayElementAtIndex(bracket);
		base.RemoveStartBracket(element, bracket);
	}

	static SerializedProperty GetFunctions(SerializedProperty element) =>
		element.FindPropertyRelative(nameof(NumberExpressionItem.startFunctions));

	/// <summary>Gives every start bracket of the row an element in the functions, and returns them.</summary>
	static SerializedProperty MatchStartBrackets(SerializedProperty element)
	{
		SerializedProperty functions = GetFunctions(element);
		int oldSize = functions.arraySize;
		functions.arraySize = element.FindPropertyRelative(nameof(ExpressionItem.startBrackets)).intValue;
		for (int i = oldSize; i < functions.arraySize; i++) // Unity fills it with copies of the last one
			functions.GetArrayElementAtIndex(i).enumValueIndex = (int)NumberFunction.None;
		return functions;
	}

	protected override GUIContent GetEvaluationContent(ExpressionSource source, bool thin)
	{
		if (!source.HasEvaluated) return thin ? EvaluationIcon : EvaluationFullContent;
		string result = ((IFormattable)source.BoxedResult).ToString(null, CultureInfo.InvariantCulture);
		return new("= " + result, $"Evaluated to {result}. Click to remove result.");
	}

	static NumberExpressionItem[] GetItems(ExpressionSource source) =>
		source is IntSource intSource ? intSource.items : ((FloatSource)source).items;

	protected override string GetItemResult(ExpressionSource source, int index) =>
		GetItems(source)[index].LastEvaluationResult?.ToString();

	protected override bool TryGetParameterType(Type providerType, out Type parameterType)
	{
		parameterType = providerType.GenericArgumentsOf(typeof(INumberExpressionItem<>)).FirstOrDefault();
		return parameterType != null || IsNumberState(providerType);
	}

	internal static bool IsNumberState(Type type) =>
		StateConversion.Accepted(typeof(IValue<float>)).Any(state => state.IsAssignableFrom(type));
}
#endif