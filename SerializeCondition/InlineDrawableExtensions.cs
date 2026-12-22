#if UNITY_EDITOR
using System;
using System.Reflection; 
using UnityEngine;

namespace SeriaLogic.Editor
{
	public static class InlineDrawableExtensions
	{

		public static void TryDrawInline(this UnityEditor.SerializedProperty property, Rect rect)
		{
			if (property == null) return;
			object managedObj = property.managedReferenceValue;
			if (managedObj == null)
			{
				UnityEditor.EditorGUI.PropertyField(rect, property, GUIContent.none);
				return;
			}

			if (managedObj is IConditionParams id)
			{
				UnityEngine.Object targetObject = property.serializedObject?.targetObject;
				if (targetObject != null)
					UnityEditor.Undo.RecordObject(targetObject, "Edit inline parameter data");

				UnityEditor.EditorGUI.BeginChangeCheck();
				id.Draw(rect);
				if (UnityEditor.EditorGUI.EndChangeCheck())
				{
					property.managedReferenceValue = managedObj;
					property.serializedObject?.ApplyModifiedProperties();
					if (targetObject != null)
					{
						UnityEditor.EditorUtility.SetDirty(targetObject);
						if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(targetObject))
							UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(targetObject);
					}
				}
				return;
			}

			Type paramType = managedObj.GetType();
			FieldInfo[] allFields = paramType.GetFields(BindingFlags.Public | BindingFlags.Instance);
			float spacing = UnityEditor.EditorGUIUtility.standardVerticalSpacing;
			float fieldWidth = (rect.width - (allFields.Length - 1) * spacing) / allFields.Length;
			foreach (FieldInfo field in allFields)
			{
				UnityEditor.SerializedProperty prop = property.FindPropertyRelative(field.Name);
				UnityEditor.EditorGUI.PropertyField(rect.SliceOut(fieldWidth, Side.Left), prop, GUIContent.none);
			}
		}
	}
}
#endif
