#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEditor;

namespace SeriaLogic.Editor
{
	[NoAutoStaticsCleanup]
	[CustomPropertyDrawer(typeof(BoolSource))]
	class BoolSourceDrawer : ExpressionSourceDrawer
	{
		static readonly Color _evaluatedFalseRed = new(1f, 0.7f, 0.6f);
		static readonly Color _evaluatedTrueGreen = new(0.9f, 0.95f, 0.6f);

		static GUIContent EvaluationIcon => field ??= new("▶︎", null, "Evaluate condition.");
		static GUIContent EvaluatedTrueIcon => field ??= new("✔", null, "Evaluated to TRUE.");
		static GUIContent EvaluatedFalseIcon => field ??= new("❌", null, "Evaluated to FALSE.");

		static GUIContent EvaluationFullContent =>
			field ??= new("▶︎ Not evaluated", null, "Click to evaluate.");

		static GUIContent EvaluatedTrueFullContent =>
			field ??= new("✔ Evaluated to TRUE", null, "Click to remove result.");

		static GUIContent EvaluatedFalseFullContent =>
			field ??= new("❌ Evaluated to FALSE", null, "Click to remove result.");

		static GUIContent AndContent => field ??= new("&", null, "AND: true if both sides are true. Click to change to OR.");
		static GUIContent OrContent => field ??= new("|", null, "OR: true if at least one side is true. Click to change to AND.");

		protected override string ItemsName => nameof(BoolSource.conditions);
		protected override string ItemsLabel => "inner conditions";
		protected override Type ProviderType => typeof(IParameterizedCondition);

		protected override bool DrawConstant(Rect rect, SerializedProperty constant)
		{
			if (!GUI.Button(rect, constant.boolValue ? "TRUE" : "FALSE")) return false;
			constant.boolValue = !constant.boolValue;
			return true;
		}

		protected override bool ResetConstant(SerializedProperty constant)
		{
			if (!constant.boolValue) return false;
			constant.boolValue = false;
			return true;
		}

		protected override bool DrawOperation(Rect rect, SerializedProperty operationProp)
		{
			BooleanOperation operation = (BooleanOperation)operationProp.enumValueIndex;
			if (!GUI.Button(rect, operation == BooleanOperation.And ? AndContent : OrContent)) return false;
			operationProp.enumValueIndex = (int)(operation == BooleanOperation.Or ? BooleanOperation.And : BooleanOperation.Or);
			return true;
		}

		protected override GUIContent GetEvaluationContent(ExpressionSource source, bool thin)
		{
			if (!source.HasEvaluated) return thin ? EvaluationIcon : EvaluationFullContent;
			if ((bool)source.BoxedResult) return thin ? EvaluatedTrueIcon : EvaluatedTrueFullContent;
			return thin ? EvaluatedFalseIcon : EvaluatedFalseFullContent;
		}

		protected override Color GetResultColor(ExpressionSource source, Color defaultColor) =>
			(bool)source.BoxedResult ? _evaluatedTrueGreen : _evaluatedFalseRed;

		protected override Color GetItemColor(ExpressionSource source, int index, Color defaultColor) =>
			GetColor(((BoolSource)source).conditions[index].LastEvaluationResult, defaultColor);

		protected override Color GetBracketColor(ExpressionSource source, int bracketIndex, bool isStart, Color defaultColor)
		{
			BoolSource boolSource = (BoolSource)source;
			List<Evaluation> evaluations = isStart ? boolSource.startBracketsEvaluations : boolSource.endBracketsEvaluations;
			return bracketIndex < evaluations.Count ? GetColor(evaluations[bracketIndex], defaultColor) : defaultColor;
		}

		static Color GetColor(Evaluation evaluation, Color defaultColor) => evaluation switch
		{
			Evaluation.True => _evaluatedTrueGreen,
			Evaluation.False => _evaluatedFalseRed,
			_ => defaultColor
		};

		protected override bool TryGetParameterType(Type providerType, out Type parameterType)
		{
			parameterType = ExtractParameterType(providerType);
			return parameterType != null;
		}

		/// <summary>The params of the type's own IParameterizedCondition&lt;T&gt;, else those of its state type (enum, float, int, bool in this order), or null.</summary>
		internal static Type ExtractParameterType(Type providerType)
		{
			Type own = providerType.GenericArgumentsOf(typeof(IParameterizedCondition<>)).FirstOrDefault();
			if (own != null) return own;

			Type[] states = providerType.GenericArgumentsOf(typeof(IValue<>)).ToArray();
			if (states.FirstOrDefault(t => t.IsEnum) is { } enumType) return typeof(EnumCondition<>).MakeGenericType(enumType);
			if (states.Contains(typeof(float))) return typeof(ConditionParams_Float);
			if (states.Contains(typeof(int))) return typeof(ConditionParams_Int);
			return states.Contains(typeof(bool)) ? typeof(ConditionParams_Bool) : null;
		}
	}
}
#endif