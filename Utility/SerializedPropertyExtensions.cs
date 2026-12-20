#if UNITY_EDITOR

using System;
using System.Collections;
using System.Reflection;
using UnityEditor;

namespace SeriaLogic.Editor
{
	public static class SerializedPropertyExtensions
	{
		public static object GetObjectOfProperty(this SerializedProperty prop)
		{
			if (prop == null)
				return null;

			string path = prop.propertyPath.Replace(".Array.data[", "[");
			object obj = prop.serializedObject.targetObject;
			string[] elements = path.Split('.');
			foreach (string element in elements)
			{
				obj = TryDecomposeIndexedName(element, out int index, out string elementName) ? GetValueAt_(obj, elementName, index) : GetValue_(obj, element);
			}

			return obj;
		}
		
		static bool TryDecomposeIndexedName(string indexedName, out int index, out string name)
		{
			if (!indexedName.Contains("["))
			{
				index = -1;
				name = null;
				return false;
			}

			name = indexedName[..indexedName.IndexOf("[", StringComparison.Ordinal)];
			string insideBrackets = indexedName[indexedName.IndexOf("[", StringComparison.Ordinal)..]
				.Replace("[", "")
				.Replace("]", "");
			index = Convert.ToInt32(insideBrackets);
			return true;
		}

		// Private Methods ------------------------------------------------

		static object GetValue_(object source, string memberName)
		{
			if (source == null)
				return null;
			Type type = source.GetType();


			const BindingFlags mask = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
			while (type != null)
			{
				FieldInfo field = type.GetField(memberName, mask);
				if (field != null)
					return field.GetValue(source);

				PropertyInfo p =
					type.GetProperty(memberName, mask);
				if (p != null)
					return p.GetValue(source, null);

				type = type.BaseType;
			}

			return null;
		}
		static object GetValueAt_(object source, string memberName, int index)
		{
			if (GetValue_(source, memberName) is IList sequence && sequence.Count > index && index >= 0)
				return sequence[index];
			else
				return null;
		}
	}
}
#endif