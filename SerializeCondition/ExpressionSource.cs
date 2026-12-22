using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace SeriaLogic;

/// <summary>
/// An expression set up in the Inspector: rows of objects or constants, joined with operators and brackets.
/// This part follows the change sources of the rows.
/// </summary>
[Serializable]
public abstract class ExpressionSource
{
	HashSet<IChanging> _changeSources;

	protected bool IsFollowingChanges => _changeSources != null;
	protected abstract ExpressionItem[] Items { get; }

	public abstract bool HasEvaluated { get; }

	// For the Inspector, that doesn't know the type of the value
	internal abstract object BoxedResult { get; }
	internal abstract void EvaluateBoxed();

	public virtual void ClearEvaluationData()
	{
		foreach (ExpressionItem item in Items)
			item.ClearEvaluationData();
	}

	public void FindAllPossibleChangeSources(HashSet<IChanging> changeSourcesToListen)
	{
		foreach (ExpressionItem item in Items)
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
}

/// <summary>Evaluates the rows, and raises the events of the value.</summary>
/// <typeparam name="TValue">The type of the final value.</typeparam>
/// <typeparam name="TOperand">The type the operators work with.</typeparam>
[Serializable]
public abstract class ExpressionSource<TValue, TOperand> : ExpressionSource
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

	internal override object BoxedResult => _lastEvaluationResult;
	internal override void EvaluateBoxed() => Evaluate();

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
		ClearBracketResults();
		_hasEvaluated = false;
		_lastEvaluationResult = default;
	}

	protected override void OnAnyValueChanged() => Evaluate();

	public TValue Evaluate()
	{
		RefreshChangeSourceSubscriptions();

		TValue result = ToValue(EvaluateExpression());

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

	// -------------

	protected abstract TValue ToValue(TOperand result);
	protected abstract TOperand EvaluateItem(int index);

	/// <summary>Calculates with the operator that follows the row.</summary>
	protected abstract TOperand Apply(int operatorRow, TOperand a, TOperand b);

	/// <summary>Whether the operator after the left row is calculated before the one after the right row.</summary>
	protected abstract bool IsAppliedFirst(int leftOperatorRow, int rightOperatorRow);

	/// <summary>Whether the operator after the row separates the values of a bracket, instead of calculating with them.</summary>
	protected virtual bool IsSeparator(int operatorRow) => false;

	/// <summary>The result of a bracket: its first value, unless it does something with them.</summary>
	/// <param name="startBracketIndex">Counts every opening bracket of the expression.</param>
	/// <param name="values">At least one, more only if there are separators.</param>
	protected virtual TOperand EvaluateBracket(int startBracketIndex, ReadOnlySpan<TOperand> values) => values[0];

	protected virtual void ClearBracketResults() { }

	TOperand EvaluateExpression()
	{
		ExpressionItem[] items = Items;
		if (items.Length == 0) return default;
		if (items.Length == 1 && items[0].startBrackets == 0) return EvaluateItem(0);

		ClearBracketResults();
		List<TOperand> operands = new();
		Stack<int> pending = new(); // Operators as the index of their row, opening brackets as ~index
		int startBracketCount = 0;
		int openBracketCount = 0;

		for (int i = 0; i < items.Length; i++)
		{
			for (int b = 0; b < items[i].startBrackets; b++, openBracketCount++)
				pending.Push(~startBracketCount++);

			operands.Add(EvaluateItem(i));

			// Extra closing brackets are ignored
			for (int b = 0; b < items[i].endBrackets && openBracketCount > 0; b++, openBracketCount--)
				CloseBracket();

			if (i == items.Length - 1) break;

			while (pending.TryPeek(out int previous) && previous >= 0 && !IsSeparator(previous) && IsAppliedFirst(previous, i))
				ApplyLast();
			pending.Push(i);
		}

		// Unclosed brackets end with the expression
		for (; openBracketCount > 0; openBracketCount--)
			CloseBracket();

		FinishValues();
		return operands[0];

		void CloseBracket()
		{
			int valueCount = FinishValues();
			int first = operands.Count - valueCount;
			TOperand result = EvaluateBracket(~pending.Pop(), CollectionsMarshal.AsSpan(operands)[first..]);
			operands.RemoveRange(first, valueCount);
			operands.Add(result);
		}

		// Calculates everything since the last opening bracket. Returns how many values that leaves.
		int FinishValues()
		{
			int separatorCount = 0;
			while (pending.TryPeek(out int row) && row >= 0)
			{
				if (IsSeparator(row))
				{
					pending.Pop();
					separatorCount++;
				}
				else
					ApplyLast();
			}

			return separatorCount + 1;
		}

		void ApplyLast()
		{
			TOperand b = operands[^1];
			operands.RemoveAt(operands.Count - 1);
			operands[^1] = Apply(pending.Pop(), operands[^1], b);
		}
	}
}