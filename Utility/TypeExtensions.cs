using System;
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
	}
}