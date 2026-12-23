#if UNITY_EDITOR

using System;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SeriaLogic.Editor
{
	public static partial class InterfaceObjectField_Helper
	{
		[AutoStaticsCleanup] static GUIStyle _rightAlignedMiniLabel;

		public static GUIStyle RightAlignedMiniLabel => _rightAlignedMiniLabel ??= new(EditorStyles.miniLabel)
		{ alignment = TextAnchor.MiddleRight };

		public static Object DrawObjectFieldWithDropdown(Rect position, SerializedProperty property, Type interfaceType, ObjectType objectType, Action onSelected = null) =>
			DrawObjectFieldWithDropdown(position, null, property, interfaceType, objectType, onSelected);

		/// <param name="onSelected">Called after an object is chosen in the dropdown, which happens outside of the drawing.</param>
		public static Object DrawObjectFieldWithDropdown(Rect position, GUIContent label, SerializedProperty property, Type interfaceType, ObjectType objectType, Action onSelected = null)
		{
			Rect valueRectRect = position;
			if (label != null)
			{
				EditorGUI.BeginProperty(position, label, property);
				valueRectRect = EditorGUI.PrefixLabel(position, label);
			}

			Type resolvedInterfaceType = ResolveInterfaceType(interfaceType);
			if (resolvedInterfaceType == null || !resolvedInterfaceType.IsInterface)
			{
				Debug.LogWarning($"Could not resolve an interface type from '{interfaceType?.FullName}'.");
				Object currentObjectValue = property.objectReferenceValue;
				if (label != null)
					EditorGUI.EndProperty();
				return currentObjectValue;
			}

			Object currentValue = property.objectReferenceValue;
 
			bool allowSceneObjects = objectType is ObjectType.MonoBehaviour or ObjectType.Any;

			// Create invisible button over the reference selection button
			Rect objectFieldOverlayRect = valueRectRect;
			Rect invisibleSearchButtonRect = objectFieldOverlayRect.SliceOut(20, Side.Right);

			// Draw invisible button that triggers the dropdown callback
			Color originalColor = GUI.color;
			GUI.color = new(1, 1, 1, 0);
			if (GUI.Button(invisibleSearchButtonRect, GUIContent.none))
			{
				InterfaceObjectDropdown dropdown = new(new AdvancedDropdownState(), property, resolvedInterfaceType, objectType, onSelected);
				dropdown.Show(valueRectRect);
			}
			GUI.color = originalColor;

			// Draw the ObjectField
			Type objType = objectType switch
			{
				ObjectType.MonoBehaviour => typeof(MonoBehaviour),
				ObjectType.ScriptableObject => typeof(ScriptableObject),
				ObjectType.Any => typeof(Object),
				_ => throw new ArgumentOutOfRangeException(nameof(objectType), objectType, null)
			};

			bool previousShowMixedValue = EditorGUI.showMixedValue;
			EditorGUI.showMixedValue = property.hasMultipleDifferentValues;
			EditorGUI.BeginChangeCheck();
			Object newValue = EditorGUI.ObjectField(valueRectRect, GUIContent.none, currentValue, objType, allowSceneObjects);
			if (EditorGUI.EndChangeCheck())
			{
				string interfaceName = resolvedInterfaceType.NiceTypeName();

				if (newValue != null)
				{
					string objName = newValue.name;
					if (newValue is GameObject gameObject)
						newValue = gameObject.GetComponent(resolvedInterfaceType) is { } exact && exact
							? exact
							: gameObject.GetComponents<Component>().FirstOrDefault(c => c && Fits(resolvedInterfaceType, c.GetType()));
					else if (!Fits(resolvedInterfaceType, newValue.GetType()))
						newValue = null;

					if (newValue == null)
						Debug.LogWarning($"Assigned object: {objName} does not implement required interface '{interfaceName}'.");
				}

				property.objectReferenceValue = newValue;
				currentValue = newValue;
			}
			EditorGUI.showMixedValue = previousShowMixedValue;

			if (currentValue == null && !property.hasMultipleDifferentValues)
				GUI.Label(objectFieldOverlayRect, resolvedInterfaceType.NiceTypeName(), RightAlignedMiniLabel);

			if (label != null)
				EditorGUI.EndProperty();

			return currentValue;
		}

		/// <summary>Whether a field of the interface takes the type: it implements it, a state conversion covers it, or the expressions can use it.</summary>
		internal static bool Fits(Type interfaceType, Type type) =>
			StateConversion.Accepted(interfaceType).Any(t => t.IsAssignableFrom(type)) ||
			interfaceType == typeof(IExpressionItem) && ExpressionConversions.GetTypes(type).Length > 0;

		static Type ResolveInterfaceType(Type type)
		{
			if (type == null)
				return null;

			if (type.IsInterface)
				return type;

			if (type.IsArray)
				type = type.GetElementType();

			if (type?.IsInterface == true)
				return type;

			if (type?.IsGenericType == true)
			{
				Type[] genericArguments = type.GetGenericArguments();
				if (genericArguments.Length == 1 && genericArguments[0].IsInterface)
					return genericArguments[0];
			}

			Type baseType = type?.BaseType;
			while (baseType != null)
			{
				if (baseType.IsGenericType)
				{
					Type[] genericArguments = baseType.GetGenericArguments();
					if (genericArguments.Length == 1 && genericArguments[0].IsInterface)
						return genericArguments[0];
				}

				baseType = baseType.BaseType;
			}

			return type;
		}

		public static bool DrawInvisibleDropdownButton(Rect fieldRect, bool hasObject, string placeholderText = null)
		{
			Rect objectFieldOverlayRect = fieldRect;
			Rect invisibleSearchButtonRect = objectFieldOverlayRect.SliceOut(20, Side.Right);

			Color originalColor = GUI.color;
			GUI.color = new(1, 1, 1, 0);
			bool clicked = GUI.Button(invisibleSearchButtonRect, GUIContent.none);
			GUI.color = originalColor;

			if (!hasObject && !string.IsNullOrEmpty(placeholderText))
			{
				GUI.Label(objectFieldOverlayRect, placeholderText, RightAlignedMiniLabel);
			}

			return clicked;
		}
	}
}

#endif
