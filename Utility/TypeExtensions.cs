using System;
using System.Collections.Generic;
using System.Linq;

namespace SeriaLogic
{
	static class TypeExtensions
	{
		public static string NiceTypeName(this Type type)
		{
			if (type == null)
				return string.Empty;
			if (!type.IsGenericType)
				return type.Name;

			string name = type.Name;
			int tickIndex = name.IndexOf('`');
			if (tickIndex >= 0)
				name = name[..tickIndex];

			Type[] arguments = type.GetGenericArguments();
			string args = string.Join(", ", arguments.Select(NiceTypeName));
			return $"{name}<{args}>";
		}

		/// <summary>The T of each definition&lt;T&gt; interface the type implements.</summary>
		public static IEnumerable<Type> GenericArgumentsOf(this Type type, Type definition) => type.GetInterfaces()
			.Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == definition)
			.Select(i => i.GetGenericArguments()[0]);
	}
}