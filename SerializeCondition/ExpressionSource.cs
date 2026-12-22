using System;
using System.Collections.Generic;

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

	protected virtual void OnBracketClosed(int startBracketIndex, TOperand result) { }
	protected virtual void ClearBracketResults() { }

	TOperand EvaluateExpression()
	{
		ExpressionItem[] items = Items;
		if (items.Length == 0) return default;
		if (items.Length == 1) return EvaluateItem(0);

		ClearBracketResults();
		Stack<TOperand> operands = new();
		Stack<int> pending = new(); // Operators as the index of their row, opening brackets as ~index
		int startBracketCount = 0;
		int openBracketCount = 0;

		for (int i = 0; i < items.Length; i++)
		{
			for (int b = 0; b < items[i].startBrackets; b++, openBracketCount++)
				pending.Push(~startBracketCount++);

			operands.Push(EvaluateItem(i));

			// Extra closing brackets are ignored
			for (int b = 0; b < items[i].endBrackets && openBracketCount > 0; b++, openBracketCount--)
			{
				while (pending.Peek() >= 0)
					ApplyLast();
				OnBracketClosed(~pending.Pop(), operands.Peek());
			}

			if (i == items.Length - 1) break;

			while (pending.TryPeek(out int previous) && previous >= 0 && IsAppliedFirst(previous, i))
				ApplyLast();
			pending.Push(i);
		}

		// Unclosed brackets end with the expression
		while (pending.TryPeek(out int last))
			if (last >= 0) ApplyLast();
			else pending.Pop();

		return operands.Pop();

		void ApplyLast()
		{
			TOperand b = operands.Pop();
			TOperand a = operands.Pop();
			operands.Push(Apply(pending.Pop(), a, b));
		}
	}
}