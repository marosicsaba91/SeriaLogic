#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;

namespace SeriaLogic.Editor;

/// <summary>What the object field of the expression rows asks for: anything <see cref="ExpressionConversions"/> has a type for.</summary>
interface IExpressionItem { }

/// <summary>Finds which result types an object can give in an expression, and what converts it.</summary>
[NoAutoStaticsCleanup]
static class ExpressionConversions
{
	static readonly Type[] _itemDefinitions = [typeof(ExpressionItemBool<>), typeof(ExpressionItemInt<>), typeof(ExpressionItemFloat<>)]; // In the order of ResultType
	static readonly ResultType[] _allTypes = [ResultType.Bool, ResultType.Int, ResultType.Float, ResultType.Enum];

	static readonly Dictionary<Type, Dictionary<ResultType, Type>> _cache = new();
	static readonly Dictionary<Type, ResultType[]> _typesCache = new();
	static readonly Dictionary<Type, Dictionary<ResultType, Func<object, ExpressionValue>>> _readersCache = new();

	/// <summary>The types an object can give. The ones it has without a conversion are the first.</summary>
	public static ResultType[] GetTypes(Type source)
	{
		if (_typesCache.TryGetValue(source, out ResultType[] types)) return types;
		Dictionary<ResultType, Type> conversions = GetConversions(source);
		HashSet<ResultType> own = new(PrimaryValueTypes(source).Select(ToResultType));
		types = _allTypes.Where(conversions.ContainsKey)
			.OrderByDescending(type => own.Contains(type) || IsItem(conversions[type]))
			.ToArray();
		_typesCache[source] = types;
		return types;
	}

	/// <param name="conversion">The IExpressionConversion to create, or null if the value is used, cast at most.</param>
	/// <returns>Whether the object can give the type.</returns>
	public static bool TryGet(Type source, ResultType type, out Type conversion) => GetConversions(source).TryGetValue(type, out conversion);

	/// <summary>The object's own value without a conversion, of the given type if it has more. Invalid if it has none.</summary>
	public static ExpressionValue ReadValue(object source, ResultType type)
	{
		if (!_readersCache.TryGetValue(source.GetType(), out Dictionary<ResultType, Func<object, ExpressionValue>> readers))
		{
			readers = new();
			foreach (Type value in PrimaryValueTypes(source.GetType()))
				readers.TryAdd(ToResultType(value), CreateReader(value));
			_readersCache[source.GetType()] = readers;
		}
		if (readers.Count == 0) return default;
		return readers.TryGetValue(type, out Func<object, ExpressionValue> read) ? read(source) : readers.Values.First()(source);
	}

	static Func<object, ExpressionValue> CreateReader(Type value)
	{
		if (value == typeof(bool)) return source => ((IValue<bool>)source).Value;
		if (value == typeof(int)) return source => ((IValue<int>)source).Value;
		if (value == typeof(float)) return source => ((IValue<float>)source).Value;
		return ((IExpressionConversion)Activator.CreateInstance(typeof(EnumValue<>).MakeGenericType(value))).Evaluate;
	}

	public static string GetEnumName(Type enumType) => $"{enumType.FullName}, {enumType.Assembly.GetName().Name}";

	static Dictionary<ResultType, Type> GetConversions(Type source)
	{
		if (_cache.TryGetValue(source, out Dictionary<ResultType, Type> conversions)) return conversions;

		Type[] values = PrimaryValueTypes(source).ToArray();
		bool isBool = values.Contains(typeof(bool));
		bool isInt = values.Contains(typeof(int));
		bool isFloat = values.Contains(typeof(float));
		Type enumType = values.FirstOrDefault(value => value.IsEnum);
		Type enumValue = enumType == null ? null : typeof(EnumValue<>).MakeGenericType(enumType);

		conversions = new();
		if (isBool) conversions[ResultType.Bool] = typeof(ConditionParams_Bool);
		else if (enumType != null) conversions[ResultType.Bool] = typeof(EnumCondition<>).MakeGenericType(enumType);
		else if (isFloat) conversions[ResultType.Bool] = typeof(ConditionParams_Float);
		else if (isInt) conversions[ResultType.Bool] = typeof(ConditionParams_Int);

		if (isInt || isFloat) conversions[ResultType.Int] = conversions[ResultType.Float] = null;
		else if (isBool)
		{
			conversions[ResultType.Int] = typeof(BoolAsInt);
			conversions[ResultType.Float] = typeof(BoolAsFloat);
		}

		if (enumType != null)
		{
			conversions[ResultType.Enum] = enumValue;
			if (!isInt) conversions[ResultType.Int] = enumValue;
		}

		for (int i = 0; i < _itemDefinitions.Length; i++)
			if (FindItem(source, _itemDefinitions[i]) is { } item)
				conversions[(ResultType)i] = item;

		_cache[source] = conversions;
		return conversions;
	}

	static IEnumerable<Type> PrimaryValueTypes(Type source) => source.GenericArgumentsOf(typeof(IValue<>))
		.Except(source.GenericArgumentsOf(typeof(ISecondaryValue<>)))
		.Where(type => type.IsEnum || type == typeof(bool) || type == typeof(int) || type == typeof(float));

	static ResultType ToResultType(Type type) =>
		type.IsEnum ? ResultType.Enum : type == typeof(bool) ? ResultType.Bool : type == typeof(int) ? ResultType.Int : ResultType.Float;

	static bool IsItem(Type conversion) => conversion != null && _itemDefinitions.Any(definition => GetItemTarget(conversion, definition) != null);

	/// <summary>The item written for the type, or for the closest one it derives from.</summary>
	static Type FindItem(Type source, Type definition)
	{
		Type closest = null;
		Type closestTarget = null;
		foreach (Type item in TypeCache.GetTypesDerivedFrom(definition))
		{
			if (item.IsAbstract || item.IsGenericTypeDefinition) continue;
			Type target = GetItemTarget(item, definition);
			if (!target.IsAssignableFrom(source) || closestTarget != null && !closestTarget.IsAssignableFrom(target)) continue;
			closest = item;
			closestTarget = target;
		}
		return closest;
	}

	static Type GetItemTarget(Type item, Type definition)
	{
		for (Type type = item; type != null; type = type.BaseType)
			if (type.IsGenericType && type.GetGenericTypeDefinition() == definition)
				return type.GetGenericArguments()[0];
		return null;
	}
}
#endif
