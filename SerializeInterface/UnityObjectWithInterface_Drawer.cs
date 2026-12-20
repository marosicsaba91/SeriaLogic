#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace SeriaLogic.Editor
{
	[CustomPropertyDrawer(typeof(UnityObjectWithInterfaceBase), useForChildren: true)]
	public class UnityObjectWithInterface_Drawer : PropertyDrawer
	{
		public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
		{
			SerializedProperty underlyingProperty = property.FindPropertyRelative(UnityObjectWithInterfaceHelper.FieldName_UnderlyingValue);
			GetTypeInfo(fieldInfo, out Type interfaceType);

			if (interfaceType == null) return;

			UnityObjectWithInterfaceBase value = property.GetObjectOfProperty() as UnityObjectWithInterfaceBase;
			InterfaceObjectField_Helper.DrawObjectFieldWithDropdown(position, label, underlyingProperty, interfaceType, value.UnityObjectType);
		}

		static void GetTypeInfo(FieldInfo fieldInfo, out Type interfaceType)
		{
			Type fieldType = fieldInfo.FieldType;

			if (!TryGetTypesFromInterfaceReference(fieldType, out interfaceType))
				GetTypesFromList(fieldType, out interfaceType);

			return;

			bool TryGetTypesFromInterfaceReference(Type type, out Type interfaceType)
			{
				interfaceType = null;

				if (type?.IsGenericType != true) return false;

				Type genericType = type.GetGenericTypeDefinition();
				Type baseType = typeof(UnityObjectWithInterfaceBase<>);
				if (genericType == baseType)
					type = type.BaseType;

				Type[] types = type?.GetGenericArguments();

				if (types != null && types.Length == 1)
				{
					interfaceType = types[0];
					return true;
				}

				return false;
			}

			void GetTypesFromList(Type type, out Type interfaceType)
			{
				interfaceType = null;

				Type listInterface = type.GetInterfaces()
					.FirstOrDefault(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IList<>));

				if (listInterface != null)
				{
					Type elementType = listInterface.GetGenericArguments()[0];
					TryGetTypesFromInterfaceReference(elementType, out interfaceType);
				}
			}
		}
	}
}

#endif
