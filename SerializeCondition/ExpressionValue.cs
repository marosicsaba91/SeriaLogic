using System;

namespace SeriaLogic;

public enum ResultType { Bool, Int, Float, Enum }

/// <summary>A bool, an int, a float or an enum inside an expression. The default one is invalid: it could not be calculated.</summary>
public readonly struct ExpressionValue
{
	/// <summary>0 or 1 for a bool, the numeric value for an enum.</summary>
	public Number Number { get; }
	public ResultType Type { get; }
	public Type EnumType { get; }
	public bool IsValid { get; }

	ExpressionValue(Number number, ResultType type, Type enumType = null)
	{
		Number = number;
		Type = type;
		EnumType = enumType;
		IsValid = true;
	}

	public static implicit operator ExpressionValue(bool value) => new(value ? 1 : 0, ResultType.Bool);
	public static implicit operator ExpressionValue(int value) => new(value, ResultType.Int);
	public static implicit operator ExpressionValue(float value) => new(value, ResultType.Float);
	public static implicit operator ExpressionValue(Number value) => new(value, value.IsInt ? ResultType.Int : ResultType.Float);
	public static ExpressionValue FromEnum(Type enumType, int value) => enumType == null ? default : new(value, ResultType.Enum, enumType);

	public bool IsNumber => IsValid && Type is ResultType.Int or ResultType.Float;
	public bool IsBool => IsValid && Type == ResultType.Bool;
	public bool IsTrue => IsBool && Number.ToInt() != 0;

	public bool HasSameType(ExpressionValue other) => Type == other.Type && EnumType == other.EnumType;

	/// <summary>Casts between int and float like C#, and an enum to int. Invalid if the value can't be the type.</summary>
	public ExpressionValue As(ResultType type)
	{
		if (!IsValid || type == Type) return this;
		if (type == ResultType.Int && Type != ResultType.Bool) return Number.ToInt();
		if (type == ResultType.Float && Type == ResultType.Int) return Number.ToFloat();
		return default;
	}

	public override string ToString() => !IsValid ? "" : Type switch
	{
		ResultType.Bool => IsTrue ? "true" : "false",
		ResultType.Enum => Enum.ToObject(EnumType, Number.ToInt()).ToString(),
		_ => Number.ToString()
	};
}
