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
		if (leftPrecedence != rightPrecedence) return leftPrecedence > rightPrecedence;
		return left switch
		{
			Operator.Power => false, // 2 ^ 3 ^ 2 is 2 ^ (3 ^ 2)
			Operator.Else => right == Operator.Else, // a ? b : c ? d : e is a ? b : (c ? d : e), but a ? b ? c : d : e is a ? (b ? c : d) : e
			Operator.Then or Operator.Comma => false,
			_ => true
		};
	}

	static int Precedence(Operator operation) => operation switch
	{
		Operator.Power => 7,
		Operator.Multiply or Operator.Divide or Operator.Modulo => 6,
		Operator.Add or Operator.Subtract => 5,
		Operator.Greater or Operator.Less or Operator.GreaterOrEqual or Operator.LessOrEqual => 4,
		Operator.Equal or Operator.NotEqual => 3,
		Operator.And or Operator.Or => 2, // The same for both, unlike in C#
		Operator.Then or Operator.Else => 1,
		_ => 0
	};

	/// <summary>Whether the function can have more values, separated by commas.</summary>
	public static bool TakesMoreValues(ExpressionFunction function) => function is ExpressionFunction.Min or ExpressionFunction.Max;

	public static ExpressionValue Call(ExpressionFunction function, ReadOnlySpan<ExpressionValue> values)
	{
		foreach (ExpressionValue value in values)
			if (!value.IsValid) return default;

		if (values.Length > 1 && !TakesMoreValues(function)) return default;
		if (function == ExpressionFunction.None) return values[0];
		if (function == ExpressionFunction.Not) return values[0].IsBool ? !values[0].IsTrue : default(ExpressionValue);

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

	/// <summary>condition ? a : b</summary>
	public static ExpressionValue ApplyTernary(ExpressionValue condition, ExpressionValue a, ExpressionValue b) =>
		condition.IsBool && a.IsValid && b.IsValid ? Choose(condition.IsTrue, a, b) : default;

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
