using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace SeriaLogic;

/// <summary>
/// An expression set up in the Inspector: rows of objects or constants, joined with operators and brackets.
/// This part calculates it, and follows the change sources of the rows.
/// </summary>
[Serializable]
public abstract class ExpressionSource
{
	[FormerlySerializedAs("conditions")] public ExpressionRow[] items = [];

	HashSet<IChanging> _changeSources;

	protected bool IsFollowingChanges => _changeSources != null;
	public abstract bool HasEvaluated { get; }

	// For the Inspector -------------

	/// <summary>The last result, before it is turned into the type of the source. Invalid if there is none.</summary>
	internal ExpressionValue LastResult { get; private protected set; }
	/// <summary>The results of the brackets, in the order they open and in the order they close.</summary>
	internal readonly List<ExpressionValue> startBracketResults = new();
	internal readonly List<ExpressionValue> endBracketResults = new();

	internal abstract ResultType ValueType { get; }
	internal abstract void EvaluateForInspector();
	/// <summary>The last result in the type of the source.</summary>
	internal string FormatValue() => ValueType == ResultType.Int ? LastResult.As(ResultType.Int).ToString() : LastResult.ToString();

	/// <summary>Finds the parts that can't be calculated because of their types, without reading any object.</summary>
	internal ExpressionCheck Check()
	{
		ExpressionCheck check = new();
		ExpressionValue result = Calculate(check);
		if (result.IsValid && !IsAccepted(result))
		{
			check.HasWrongResultType = true;
			check.MarkRows(0, items.Length - 1);
		}
		return check;
	}

	protected bool IsAccepted(ExpressionValue result) => ValueType == ResultType.Bool ? result.IsBool : result.IsNumber;

	// -------------

	public virtual void ClearEvaluationData()
	{
		foreach (ExpressionRow item in items)
			item.LastResult = item.LastObjectValue = default;
		startBracketResults.Clear();
		endBracketResults.Clear();
		LastResult = default;
	}

	public void FindAllPossibleChangeSources(HashSet<IChanging> changeSourcesToListen)
	{
		foreach (ExpressionRow item in items)
			if (item.conditionProvider != null && item.conditionProvider is IChangingObjectProvider provider)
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

	protected abstract void OnAnyValueChanged();

	protected void StartFollowingChanges()
	{
		if (_changeSources != null) return;
		_changeSources = new();
		RefreshChangeSourceSubscriptions();
	}

	protected void StopFollowingChanges()
	{
		if (_changeSources == null) return;
		foreach (IChanging changeSource in _changeSources)
			changeSource.StateChanged -= OnAnyValueChanged;
		_changeSources = null;
	}

	readonly struct Operand
	{
		public readonly ExpressionValue value;
		public readonly int first, last; // Rows

		public Operand(ExpressionValue value, int first, int last)
		{
			this.value = value;
			this.first = first;
			this.last = last;
		}
	}

	/// <param name="check">Null to evaluate the rows. Otherwise only the types are calculated, and the errors are added to it.</param>
	private protected ExpressionValue Calculate(ExpressionCheck check)
	{
		if (items.Length == 0) return default;
		if (items.Length == 1 && items[0].startBrackets == 0) return EvaluateRow(0);

		if (check == null)
		{
			startBracketResults.Clear();
			endBracketResults.Clear();
		}

		List<Operand> operands = new();
		Stack<int> pending = new(); // Operators as the index of their row, opening brackets as ~index
		int startBracketCount = 0;
		int openBracketCount = 0;

		for (int i = 0; i < items.Length; i++)
		{
			for (int b = 0; b < items[i].startBrackets; b++, openBracketCount++)
				pending.Push(~startBracketCount++);

			operands.Add(new(EvaluateRow(i), i, i));

			// Extra closing brackets are ignored
			for (int b = 0; b < items[i].endBrackets && openBracketCount > 0; b++, openBracketCount--)
				CloseBracket();

			if (i == items.Length - 1) break;

			while (pending.TryPeek(out int previous) && previous >= 0 &&
				ExpressionOperations.IsAppliedFirst(items[previous].operation, items[i].operation))
				ApplyLast();
			pending.Push(i);
		}

		// Unclosed brackets end with the expression
		for (; openBracketCount > 0; openBracketCount--)
			CloseBracket();

		return FinishValues(ExpressionFunction.None).value;

		ExpressionValue EvaluateRow(int index)
		{
			ExpressionRow row = items[index];
			ExpressionValue value = check == null ? row.Evaluate() : row.Sample();
			if (check == null)
			{
				row.LastResult = value;
#if UNITY_EDITOR
				row.LastObjectValue = row.conditionProvider == null ? default : Editor.ExpressionConversions.ReadValue(row.conditionProvider, row.type);
#endif
			}
			else if (!value.IsValid) check.MarkRows(index, index);
			return value;
		}

		void CloseBracket()
		{
			int bracket = FindOpenBracket();
			ExpressionFunction function = GetFunction(bracket);
			Operand result = FinishValues(function);
			pending.Pop();
			operands.Add(result);

			if (check == null)
			{
				while (startBracketResults.Count <= bracket) startBracketResults.Add(default);
				startBracketResults[bracket] = result.value;
				endBracketResults.Add(result.value);
			}
			else if (!result.value.IsValid && function != ExpressionFunction.None)
			{
				check.MarkRows(result.first, result.last);
				check.StartBrackets.Add(bracket);
			}
		}

		int FindOpenBracket()
		{
			foreach (int entry in pending)
				if (entry < 0) return ~entry;
			throw new InvalidOperationException();
		}

		// Calculates everything since the last opening bracket, and takes it off the operands.
		Operand FinishValues(ExpressionFunction function)
		{
			int valueCount = 1;
			while (pending.TryPeek(out int row) && row >= 0)
			{
				if (items[row].operation != Operator.Comma)
				{
					ApplyLast();
					continue;
				}
				pending.Pop();
				valueCount++;
			}

			int start = operands.Count - valueCount;
			ExpressionValue[] values = new ExpressionValue[valueCount];
			bool areValid = true;
			for (int i = 0; i < values.Length; i++)
			{
				values[i] = operands[start + i].value;
				areValid &= values[i].IsValid;
			}

			Operand result = new(ExpressionOperations.Call(function, values), operands[start].first, operands[^1].last);
			if (areValid && !result.value.IsValid) check?.MarkRows(result.first, result.last);
			operands.RemoveRange(start, values.Length);
			return result;
		}

		void ApplyLast()
		{
			Operand b = operands[^1];
			operands.RemoveAt(operands.Count - 1);
			Operand a = operands[^1];
			Operator operation = items[pending.Pop()].operation;
			if (operation == Operator.Else && pending.TryPeek(out int previous) && previous >= 0 && items[previous].operation == Operator.Then)
			{
				pending.Pop();
				operands.RemoveAt(operands.Count - 1);
				Operand condition = operands[^1];
				ExpressionValue chosen = ExpressionOperations.ApplyTernary(condition.value, a.value, b.value);
				operands[^1] = new(chosen, condition.first, b.last);
				if (condition.value.IsValid && a.value.IsValid && b.value.IsValid && !chosen.IsValid) check?.MarkRows(condition.first, b.last);
				return;
			}

			// A ? or : without its pair gives an invalid value here
			ExpressionValue result = ExpressionOperations.Apply(operation, a.value, b.value);
			operands[^1] = new(result, a.first, b.last);

			if (check == null) return;
			if (a.value.IsValid && b.value.IsValid && !result.IsValid) check.MarkRows(a.first, b.last);
			if (operation is not (Operator.Equal or Operator.NotEqual)) return;
			if (a.first == a.last && b.value.EnumType != null) check.ComparedEnums[a.first] = b.value.EnumType;
			if (b.first == b.last && a.value.EnumType != null) check.ComparedEnums[b.first] = a.value.EnumType;
		}
	}

	ExpressionFunction GetFunction(int startBracketIndex)
	{
		foreach (ExpressionRow item in items)
		{
			if (startBracketIndex < item.startBrackets) return item.GetStartFunction(startBracketIndex);
			startBracketIndex -= item.startBrackets;
		}
		return ExpressionFunction.None;
	}
}

/// <summary>What <see cref="ExpressionSource.Check"/> finds.</summary>
class ExpressionCheck
{
	public readonly HashSet<int> Rows = new();
	public readonly HashSet<int> StartBrackets = new();
	/// <summary>The expression is correct, but the source can't take its result.</summary>
	public bool HasWrongResultType;
	/// <summary>The enum type on the other side of the == or != of a row.</summary>
	public readonly Dictionary<int, Type> ComparedEnums = new();

	public void MarkRows(int first, int last)
	{
		for (int i = first; i <= last; i++) Rows.Add(i);
	}
}

/// <summary>Evaluates the rows, and raises the events of the value.</summary>
/// <typeparam name="TValue">The type of the final value.</typeparam>
[Serializable]
public abstract class ExpressionSource<TValue> : ExpressionSource
{
	public event Action<TValue> Evaluated;
	Action<TValue> _onValueChangedTo;
	Action _onValueChanged;

	bool _hasEvaluated;
	TValue _lastEvaluationResult;
	bool _isResultFollowed; // The last evaluation ran while listening to the change sources

	public override bool HasEvaluated => _hasEvaluated;
	public TValue LastEvaluationResult => _lastEvaluationResult;

	/// <summary>
	/// The current value: the last evaluated one while something is subscribed to the changes, as it is kept up to date then.
	/// Evaluates otherwise, or if that has not happened yet.
	/// </summary>
	public TValue Value => _hasEvaluated && _isResultFollowed ? _lastEvaluationResult : Evaluate();

	internal override void EvaluateForInspector() => Evaluate();

	/// <summary>Raised with the new value when it changes.</summary>
	public event Action<TValue> ValueChangedTo
	{
		add
		{
			StartFollowingChanges();
			_onValueChangedTo += value;
		}
		remove
		{
			_onValueChangedTo -= value;
			StopFollowingChangesIfUnused();
		}
	}

	/// <summary>Raised when the value changes, right after <see cref="ValueChangedTo"/>.</summary>
	public event Action ValueChanged
	{
		add
		{
			StartFollowingChanges();
			_onValueChanged += value;
		}
		remove
		{
			_onValueChanged -= value;
			StopFollowingChangesIfUnused();
		}
	}

	protected virtual bool HasSubscribers => _onValueChangedTo != null || _onValueChanged != null;

	protected void StopFollowingChangesIfUnused()
	{
		if (HasSubscribers) return;
		StopFollowingChanges();
		_isResultFollowed = false;
	}

	public override void ClearEvaluationData()
	{
		base.ClearEvaluationData();
		_hasEvaluated = false;
		_lastEvaluationResult = default;
	}

	protected override void OnAnyValueChanged() => Evaluate();

	public TValue Evaluate()
	{
		RefreshChangeSourceSubscriptions();

		LastResult = Calculate(null);
		TValue result = default;
		if (IsAccepted(LastResult))
			result = ToValue(LastResult);
		else if (items.Length > 0)
			Debug.LogError($"A {GetType().Name} can't be calculated, because the types in it don't fit. The Inspector shows them in red.");

		_isResultFollowed = IsFollowingChanges;
		Evaluated?.Invoke(result);
		if (_hasEvaluated && EqualityComparer<TValue>.Default.Equals(_lastEvaluationResult, result)) return result;

		_hasEvaluated = true;
		_lastEvaluationResult = result;
		RaiseValueChanged(result);
		return result;
	}

	protected virtual void RaiseValueChanged(TValue result)
	{
		_onValueChangedTo?.Invoke(result);
		_onValueChanged?.Invoke();
	}

	/// <summary>Turns an accepted result into the type of the source.</summary>
	protected abstract TValue ToValue(ExpressionValue result);
}
