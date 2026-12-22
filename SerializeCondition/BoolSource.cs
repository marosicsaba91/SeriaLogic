using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Scripting.APIUpdating;
using Object = UnityEngine.Object;

namespace SeriaLogic
{
	public enum Evaluation { Non, True, False }

	public enum BooleanOperation { Or, And }

	[Serializable]
	public class SerializedConditionItem
	{
		public Object conditionProvider;
		[FormerlySerializedAs("parameteredData")]
		[SerializeReference] public object parameterizedData;
		[Tooltip("The value of the condition while no object is assigned.")]
		public bool constantValue;

		public BooleanOperation operation;
		public int startBrackets;
		public int endBrackets;

		public Evaluation LastEvaluationResult { get; private set; }

		public void ClearEvaluationData() => LastEvaluationResult = Evaluation.Non;

		public bool Evaluate()
		{
			// Without a provider the condition is a constant. A provider's own condition wins; any other int, float, bool or
			// enum state is evaluated by the params.
			bool evaluation = conditionProvider == null
				? constantValue
				: conditionProvider is IParameterizedCondition own
					? own.Evaluate(parameterizedData)
					: parameterizedData is IStateConditionParams stateParams && stateParams.EvaluateState(conditionProvider);
			LastEvaluationResult = evaluation ? Evaluation.True : Evaluation.False;

			return evaluation;
		}
	}

	[Serializable]
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "SeriaLogic", sourceClassName: "SerializedCondition")]
	public partial class BoolSource
	{
		public SerializedConditionItem[] conditions = [];
		HashSet<IChanging> _changeSources = null;

		public event Action<bool> Evaluated;
		Action<bool> _onValueChangedTo;
		Action _onValueChanged;
		Action _switchedOn;
		Action _switchedOff;

		Evaluation _lastEvaluationResult;
		bool _isResultFollowed; // The last evaluation ran while listening to the change sources

		public bool HasEvaluated => _lastEvaluationResult != Evaluation.Non;
		public bool LastEvaluationResult => _lastEvaluationResult == Evaluation.True;

		/// <summary>
		/// The current value: the last evaluated one while something is subscribed to the changes, as it is kept up to date then.
		/// Evaluates otherwise, or if that has not happened yet.
		/// </summary>
		public bool Value => HasEvaluated && _isResultFollowed ? LastEvaluationResult : Evaluate();

		public List<Evaluation> endBracketsEvaluations = [];
		public List<Evaluation> startBracketsEvaluations = [];

		public void ClearEvaluationData()
		{
			if (conditions != null)
				foreach (SerializedConditionItem condition in conditions)
					condition?.ClearEvaluationData();

			endBracketsEvaluations.Clear();
			startBracketsEvaluations.Clear();
			_lastEvaluationResult = Evaluation.Non;
		}

		public void FindAllPossibleChangeSources(HashSet<IChanging> changeSourcesToListen)
		{
			if (conditions == null || changeSourcesToListen == null) return;

			foreach (SerializedConditionItem condition in conditions)
				if (condition?.conditionProvider != null && condition.conditionProvider is IChangingObjectProvider provider)
					provider.CollectChangingObjects(changeSourcesToListen);
		}

		public void NotifyDefinitionChanged()
		{
			ClearEvaluationData();
			RefreshChangeSourceSubscriptions();
		}

		public void RefreshChangeSourceSubscriptions()
		{
			if (_changeSources == null) return;

			HashSet<IChanging> refreshedSources = new();
			FindAllPossibleChangeSources(refreshedSources);
			refreshedSources.Remove(null);

			foreach (IChanging changeSource in _changeSources)
				if (!refreshedSources.Contains(changeSource))
					changeSource.StateChanged -= OnAnyValueChanged;

			foreach (IChanging changeSource in refreshedSources)
				if (!_changeSources.Contains(changeSource))
					changeSource.StateChanged += OnAnyValueChanged;

			_changeSources = refreshedSources;
		}

		public bool Evaluate()
		{
			RefreshChangeSourceSubscriptions();

			bool result = (conditions?.Length ?? 0) switch
			{
				0 => false,
				1 => conditions![0]?.Evaluate() ?? false,
				_ => Evaluate_Internal()
			};

			_isResultFollowed = _changeSources != null;
			Evaluated?.Invoke(result);
			if (HasEvaluated && LastEvaluationResult == result) return result;

			_lastEvaluationResult = result ? Evaluation.True : Evaluation.False;
			_onValueChangedTo?.Invoke(result);
			_onValueChanged?.Invoke();
			if (result)
				_switchedOn?.Invoke();
			else
				_switchedOff?.Invoke();

			return result;
		}


		void OnAnyValueChanged() => Evaluate();

		/// <summary>Raised with the new value when it changes.</summary>
		public event Action<bool> ValueChangedTo
		{
			add
			{
				TryRegisterToAllChangeSources();
				_onValueChangedTo += value;
			}
			remove
			{
				_onValueChangedTo -= value;
				TryUnRegisterToAllChangeSources();
			}
		}

		/// <summary>Raised when the value changes, right after <see cref="ValueChangedTo"/>.</summary>
		public event Action ValueChanged
		{
			add
			{
				TryRegisterToAllChangeSources();
				_onValueChanged += value;
			}
			remove
			{
				_onValueChanged -= value;
				TryUnRegisterToAllChangeSources();
			}
		}


		public event Action SwitchedOn
		{
			add
			{
				TryRegisterToAllChangeSources();
				_switchedOn += value;
			}
			remove
			{
				_switchedOn -= value;
				TryUnRegisterToAllChangeSources();
			}
		}

		public event Action SwitchedOff
		{
			add
			{
				TryRegisterToAllChangeSources();
				_switchedOff += value;
			}
			remove
			{
				_switchedOff -= value;
				TryUnRegisterToAllChangeSources();
			}
		}

		void TryRegisterToAllChangeSources()
		{
			if (_changeSources != null) return;
			_changeSources = new();
			FindAllPossibleChangeSources(_changeSources);
			_changeSources.Remove(null);

			foreach (IChanging changeSource in _changeSources)
				changeSource.StateChanged += OnAnyValueChanged;
		}

		void TryUnRegisterToAllChangeSources()
		{
			if (_changeSources == null || _onValueChangedTo != null || _onValueChanged != null || _switchedOn != null || _switchedOff != null) return;
			foreach (IChanging changeSource in _changeSources)
				changeSource.StateChanged -= OnAnyValueChanged;
			_changeSources = null;
			_isResultFollowed = false;
		}

		// -------------

		struct EvalState
		{
			public bool result;
			public BooleanOperation nextOperation;
			public bool nasValue;
		}

		bool Evaluate_Internal()
		{
			if (conditions == null || conditions.Length == 0)
				return false;

			// Clear all evaluation data first
			foreach (SerializedConditionItem condition in conditions)
				condition?.ClearEvaluationData();

			endBracketsEvaluations.Clear();
			startBracketsEvaluations.Clear();
			Stack<EvalState> evalStack = new();

			// Initialize the root level state
			EvalState currentState = new()
			{
				result = false,
				nextOperation = BooleanOperation.And, // Doesn't matter for first value
				nasValue = false
			};

			// Single pass through all conditions - O(n)
			for (int i = 0; i < conditions.Length; i++)
			{
				SerializedConditionItem condition = conditions[i];
				int startBrackets = condition?.startBrackets ?? 0;
				int endBrackets = condition?.endBrackets ?? 0;

				// Push state onto stack for each opening bracket and record their evaluations
				for (int b = 0; b < startBrackets; b++)
				{
					evalStack.Push(currentState);
					currentState = new()
					{
						result = false,
						nextOperation = BooleanOperation.And,
						nasValue = false
					};
				}

				// Evaluate current condition
				bool conditionResult = condition?.Evaluate() ?? false;

				// Apply the condition result to current state
				if (!currentState.nasValue)
				{
					// First value at this bracket level
					currentState.result = conditionResult;
					currentState.nasValue = true;
				}
				else
				{
					// Apply operation with previous result
					if (currentState.nextOperation == BooleanOperation.And)
						currentState.result = currentState.result && conditionResult;
					else // Or
						currentState.result = currentState.result || conditionResult;
				}

				// Pop state from stack for each closing bracket
				for (int b = 0; b < endBrackets; b++)
				{
					if (evalStack.Count == 0)
						break; // Mismatched brackets - ignore extra closing brackets

					bool bracketResult = currentState.result;
					endBracketsEvaluations.Add(bracketResult ? Evaluation.True : Evaluation.False);

					currentState = evalStack.Pop();

					// Apply bracket result to parent level
					if (!currentState.nasValue)
					{
						currentState.result = bracketResult;
						currentState.nasValue = true;
					}
					else
					{
						if (currentState.nextOperation == BooleanOperation.And)
							currentState.result = currentState.result && bracketResult;
						else // Or
							currentState.result = currentState.result || bracketResult;
					}
				}

				// Store the operation for the next condition (if not last)
				if (i < conditions.Length - 1)
					currentState.nextOperation = condition?.operation ?? BooleanOperation.And;
			}

			if (Application.isEditor)
				SetupBracketEvaluations();

			// Return final result (should be at root level if brackets are balanced)
			return currentState.result;
		}


		void SetupBracketEvaluations()
		{
			startBracketsEvaluations.Clear();
			if (conditions == null || conditions.Length == 0)
				return;

			// Pre-size start evaluations for each opening bracket in encounter order.
			for (int i = 0; i < conditions.Length; i++)
				for (int b = 0; b < (conditions[i]?.startBrackets ?? 0); b++)
					startBracketsEvaluations.Add(Evaluation.Non);

			Stack<int> openBracketIndices = new();
			int startIndex = 0;
			int endIndex = 0;

			for (int i = 0; i < conditions.Length; i++)
			{
				SerializedConditionItem condition = conditions[i];
				if (condition == null) continue;

				// Record opening brackets.
				for (int b = 0; b < condition.startBrackets; b++)
				{
					openBracketIndices.Push(startIndex);
					startIndex++;
				}

				// Match closing brackets to the most recent opening bracket.
				for (int b = 0; b < condition.endBrackets; b++)
				{
					if (openBracketIndices.Count == 0)
						break;

					int openIndex = openBracketIndices.Pop();
					Evaluation eval = endIndex < endBracketsEvaluations.Count
						? endBracketsEvaluations[endIndex]
						: Evaluation.Non;
					startBracketsEvaluations[openIndex] = eval;
					endIndex++;
				}
			}
		}
	}
}
