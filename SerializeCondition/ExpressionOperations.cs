using System;

namespace SeriaLogic;

/// <summary>The operators and functions. They give an invalid value for types they don't take: nothing is converted silently.</summary>
static class ExpressionOperations
{
	public static ExpressionValue Apply(Operator operation, ExpressionValue a, ExpressionValue b)
	{
		if (!a.IsValid || !b.IsValid) return default;
		if (operation is Operator.And or Operator.Or)
		{
			if (!a.IsBool || !b.IsBool) return default;
			return operation == Operator.And ? a.IsTrue && b.IsTrue : a.IsTrue || b.IsTrue;
		}

		bool areNumbers = a.IsNumber && b.IsNumber;
		if (operation is Operator.Equal or Operator.NotEqual)
		{
			if (!areNumbers && !a.HasSameType(b)) return default;
			return Number.IsEqual(a.Number, b.Number) == (operation == Operator.Equal);
		}

		if (!areNumbers) return default;
		return operation switch
		{
			Operator.Add => a.Number + b.Number,
			Operator.Subtract => a.Number - b.Number,
			Operator.Multiply => a.Number * b.Number,
			Operator.Divide => a.Number / b.Number,
			Operator.Modulo => a.Number % b.Number,
			Operator.Power => Number.Power(a.Number, b.Number),
			Operator.Greater => Number.IsLess(b.Number, a.Number),
			Operator.Less => Number.IsLess(a.Number, b.Number),
			Operator.GreaterOrEqual => Number.IsLess(b.Number, a.Number) || Number.IsEqual(a.Number, b.Number),
			Operator.LessOrEqual => Number.IsLess(a.Number, b.Number) || Number.IsEqual(a.Number, b.Number),
			_ => default(ExpressionValue)
		};
	}

	/// <summary>Whether the left one of two operators is calculated first.</summary>
	public static bool IsAppliedFirst(Operator left, Operator right)
	{
		int leftPrecedence = Precedence(left);
		int rightPrecedence = Precedence(right);
		return leftPrecedence > rightPrecedence || leftPrecedence == rightPrecedence && left != Operator.Power; // 2 ^ 3 ^ 2 is 2 ^ (3 ^ 2)
	}

	static int Precedence(Operator operation) => operation switch
	{
		Operator.Power => 6,
		Operator.Multiply or Operator.Divide or Operator.Modulo => 5,
		Operator.Add or Operator.Subtract => 4,
		Operator.Greater or Operator.Less or Operator.GreaterOrEqual or Operator.LessOrEqual => 3,
		Operator.Equal or Operator.NotEqual => 2,
		Operator.And or Operator.Or => 1, // The same for both, unlike in C#
		_ => 0
	};

	public static bool IsSeparator(Operator operation) => operation is Operator.Comma or Operator.Then or Operator.Else;

	/// <summary>Whether the operator can separate the values of the function.</summary>
	public static bool IsSeparatorOf(Operator operation, ExpressionFunction function) => function switch
	{
		ExpressionFunction.Min or ExpressionFunction.Max => operation == Operator.Comma,
		ExpressionFunction.Ternary => operation is Operator.Then or Operator.Else,
		_ => false
	};

	/// <param name="separators">The ones between the values, one less than the values.</param>
	public static ExpressionValue Call(ExpressionFunction function, ReadOnlySpan<ExpressionValue> values, ReadOnlySpan<Operator> separators)
	{
		foreach (ExpressionValue value in values)
			if (!value.IsValid) return default;

		if (function == ExpressionFunction.Ternary)
			return separators.Length == 2 && separators[0] == Operator.Then && separators[1] == Operator.Else && values[0].IsBool
				? Choose(values[0].IsTrue, values[1], values[2])
				: default;

		foreach (Operator separator in separators)
			if (!IsSeparatorOf(separator, function)) return default;

		if (function == ExpressionFunction.None) return values[0];

		foreach (ExpressionValue value in values)
			if (!value.IsNumber) return default;

		Number first = values[0].Number;
		return function switch
		{
			ExpressionFunction.Abs => Number.Abs(first),
			ExpressionFunction.Sin => Number.SinOfDegrees(first),
			ExpressionFunction.Cos => Number.CosOfDegrees(first),
			ExpressionFunction.Sign => Number.Sign(first),
			ExpressionFunction.Round => Number.Round(first),
			ExpressionFunction.Min or ExpressionFunction.Max => MinOrMax(values, function == ExpressionFunction.Min),
			_ => default(ExpressionValue)
		};
	}

	// The type can't depend on which value is chosen, so an int next to a float is a float.
	static ExpressionValue Choose(bool condition, ExpressionValue a, ExpressionValue b)
	{
		ExpressionValue chosen = condition ? a : b;
		if (a.HasSameType(b)) return chosen;
		return a.IsNumber && b.IsNumber ? chosen.As(ResultType.Float) : default;
	}

	static ExpressionValue MinOrMax(ReadOnlySpan<ExpressionValue> values, bool isMin)
	{
		ExpressionValue result = values[0];
		foreach (ExpressionValue value in values)
			result = Choose(isMin == Number.IsLess(result.Number, value.Number), result, value);
		return result;
	}
}
