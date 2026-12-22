using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	public enum Evaluation { Non, True, False }

	public enum BooleanOperation { Or, And }

	[Serializable]
	public class SerializedConditionItem : ExpressionItem
	{
		[Tooltip("The value of the condition while no object is assigned.")]
		public bool constantValue;

		public BooleanOperation operation;

		public Evaluation LastEvaluationResult { get; private set; }

		public override void ClearEvaluationData() => LastEvaluationResult = Evaluation.Non;

		public bool Evaluate()
		{
			// Without a provider the condition is a constant.
			bool evaluation;
			if (conditionProvider == null)
				evaluation = constantValue;
			else if (parameterizedData is IConditionParams conditionParams)
				evaluation = conditionParams.Evaluate(conditionProvider);
			else
			{
				Debug.LogError($"The condition on {conditionProvider.name} has no params to evaluate it.", conditionProvider);
				evaluation = false;
			}

			LastEvaluationResult = evaluation ? Evaluation.True : Evaluation.False;

			return evaluation;
		}
	}

	[Serializable]
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "SeriaLogic", sourceClassName: "SerializedCondition")]
	public partial class BoolSource : ExpressionSource<bool, bool>
	{
		public SerializedConditionItem[] conditions = [];

		Action _switchedOn;
		Action _switchedOff;

		public List<Evaluation> endBracketsEvaluations = [];
		public List<Evaluation> startBracketsEvaluations = [];

		public event Action SwitchedOn
		{
			add
			{
				StartFollowingChanges();
				_switchedOn += value;
			}
			remove
			{
				_switchedOn -= value;
				StopFollowingChangesIfUnused();
			}
		}

		public event Action SwitchedOff
		{
			add
			{
				StartFollowingChanges();
				_switchedOff += value;
			}
			remove
			{
				_switchedOff -= value;
				StopFollowingChangesIfUnused();
			}
		}

		protected override bool HasSubscribers => base.HasSubscribers || _switchedOn != null || _switchedOff != null;

		protected override void RaiseValueChanged(bool result)
		{
			base.RaiseValueChanged(result);
			if (result)
				_switchedOn?.Invoke();
			else
				_switchedOff?.Invoke();
		}

		// -------------

		protected override ExpressionItem[] Items => conditions;
		protected override bool ToValue(bool result) => result;
		protected override bool EvaluateItem(int index) => conditions[index].Evaluate();

		protected override bool Apply(int operatorRow, bool a, bool b) =>
			conditions[operatorRow].operation == BooleanOperation.And ? a && b : a || b;

		// AND and OR have the same precedence
		protected override bool IsAppliedFirst(int leftOperatorRow, int rightOperatorRow) => true;

		protected override bool EvaluateBracket(int startBracketIndex, ReadOnlySpan<bool> values)
		{
			Evaluation evaluation = values[0] ? Evaluation.True : Evaluation.False;
			endBracketsEvaluations.Add(evaluation);
			while (startBracketsEvaluations.Count <= startBracketIndex)
				startBracketsEvaluations.Add(Evaluation.Non);
			startBracketsEvaluations[startBracketIndex] = evaluation;
			return values[0];
		}

		protected override void ClearBracketResults()
		{
			endBracketsEvaluations.Clear();
			startBracketsEvaluations.Clear();
		}
	}
}