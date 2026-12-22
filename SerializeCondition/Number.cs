using System.Globalization;
using UnityEngine;

namespace SeriaLogic;

/// <summary>
/// An int or a float. + - * % keep two ints an int and work with floats otherwise, like in C#. / and ^ always give a float.
/// </summary>
public readonly struct Number
{
	readonly int _int;
	readonly float _float;

	public bool IsInt { get; }

	Number(int value)
	{
		_int = value;
		_float = value;
		IsInt = true;
	}

	Number(float value)
	{
		_int = 0;
		_float = value;
		IsInt = false;
	}

	public static implicit operator Number(int value) => new(value);
	public static implicit operator Number(float value) => new(value);

	public float ToFloat() => _float;

	/// <summary>Truncates like a C# cast. Infinity and what doesn't fit become the biggest or smallest int, NaN becomes 0.</summary>
	public int ToInt()
	{
		if (IsInt) return _int;
		if (float.IsNaN(_float)) return 0;
		if (_float >= int.MaxValue) return int.MaxValue;
		return _float <= int.MinValue ? int.MinValue : (int)_float;
	}

	public static Number operator +(Number a, Number b) => a.IsInt && b.IsInt ? new(a._int + b._int) : new(a._float + b._float);
	public static Number operator -(Number a, Number b) => a.IsInt && b.IsInt ? new(a._int - b._int) : new(a._float - b._float);
	public static Number operator *(Number a, Number b) => a.IsInt && b.IsInt ? new(a._int * b._int) : new(a._float * b._float);

	/// <summary>Dividing by 0 gives infinity, but 0 / 0 is 0.</summary>
	public static Number operator /(Number a, Number b) => a._float == 0 && b._float == 0 ? new(0f) : new(a._float / b._float);

	/// <summary>x % 0 is 0.</summary>
	public static Number operator %(Number a, Number b)
	{
		if (!a.IsInt || !b.IsInt) return b._float == 0 ? new(0f) : new(a._float % b._float);
		return b._int is 0 or -1 ? new(0) : new(a._int % b._int); // int.MinValue % -1 throws in C#
	}

	public static Number Power(Number a, Number b) => new(Mathf.Pow(a._float, b._float));

	/// <summary>1 if both are other than 0, else 0.</summary>
	public static Number And(Number a, Number b) => a._float != 0 && b._float != 0 ? 1 : 0;
	/// <summary>1 if any of them is other than 0, else 0.</summary>
	public static Number Or(Number a, Number b) => a._float != 0 || b._float != 0 ? 1 : 0;

	public static Number Abs(Number a) => a.IsInt ? new(a._int < 0 ? -a._int : a._int) : new(Mathf.Abs(a._float));
	/// <summary>-1, 0 or 1. Unlike Mathf.Sign, it is 0 for 0.</summary>
	public static Number Sign(Number a) => a._float > 0 ? 1 : a._float < 0 ? -1 : 0;
	/// <summary>Halves round to the even number, like in Mathf.Round.</summary>
	public static Number Round(Number a) => a.IsInt ? a : new(Mathf.Round(a._float));
	public static Number SinOfDegrees(Number a) => new(Mathf.Sin(a._float * Mathf.Deg2Rad));
	public static Number CosOfDegrees(Number a) => new(Mathf.Cos(a._float * Mathf.Deg2Rad));

	public static Number Min(Number a, Number b) => IsLess(b, a) ? b : a;
	public static Number Max(Number a, Number b) => IsLess(a, b) ? b : a;
	static bool IsLess(Number a, Number b) => a.IsInt && b.IsInt ? a._int < b._int : a._float < b._float;

	public override string ToString() =>
		IsInt ? _int.ToString(CultureInfo.InvariantCulture) : _float.ToString(CultureInfo.InvariantCulture);
}