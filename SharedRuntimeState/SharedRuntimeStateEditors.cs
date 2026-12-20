#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace SeriaLogic
{
	/// <summary>Shows the live Value of a runtime state, editable in Play mode.</summary>
	[CustomEditor(typeof(SharedRuntimeGlobalState<>), true)]
	public class SharedRuntimeGlobalStateEditor : UnityEditor.Editor
	{
		public override void OnInspectorGUI()
		{
			DrawDefaultInspector();
			DrawValue(target);
		}

		public override bool RequiresConstantRepaint() => Application.isPlaying;

		public static void DrawValue(UnityEngine.Object target)
		{
			PropertyInfo property = target.GetType().GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
			if (property == null || !property.CanRead || !property.CanWrite) return;

			Type type = property.PropertyType;
			object value = property.GetValue(target);

			GUI.enabled = Application.isPlaying;
			EditorGUI.BeginChangeCheck();
			object newValue = value;
			if (type == typeof(int)) newValue = EditorGUILayout.IntField("Value", (int)value);
			else if (type == typeof(float)) newValue = EditorGUILayout.FloatField("Value", (float)value);
			else if (type == typeof(bool)) newValue = EditorGUILayout.Toggle("Value", (bool)value);
			else if (type == typeof(string)) newValue = EditorGUILayout.TextField("Value", (string)value ?? "");
			else if (type == typeof(Vector2)) newValue = EditorGUILayout.Vector2Field("Value", (Vector2)value);
			else if (type == typeof(Vector3)) newValue = EditorGUILayout.Vector3Field("Value", (Vector3)value);
			else if (type == typeof(Color)) newValue = EditorGUILayout.ColorField("Value", (Color)value);
			else if (type.IsEnum) newValue = EditorGUILayout.EnumPopup("Value", (Enum)value);
			else EditorGUILayout.LabelField("Value", value?.ToString() ?? "null");
			if (EditorGUI.EndChangeCheck())
			{
				property.SetValue(target, newValue);
				EditorUtility.SetDirty(target);
			}
			GUI.enabled = true;
		}
	}

	[CustomEditor(typeof(SharedRuntimeState<>), true)]
	public class SharedRuntimeStateEditor : SharedRuntimeGlobalStateEditor { }

	/// <summary>An Invoke button in Play mode for the events.</summary>
	[CustomEditor(typeof(SharedRuntimeEvent), true)]
	public class SharedRuntimeEventEditor : UnityEditor.Editor
	{
		public override void OnInspectorGUI()
		{
			DrawDefaultInspector();
			GUI.enabled = Application.isPlaying;
			if (GUILayout.Button("Invoke")) ((IEvent)target).Invoke();
			GUI.enabled = true;
		}
	}

	[CustomEditor(typeof(SharedRuntimeGlobalEvent), true)]
	public class SharedRuntimeGlobalEventEditor : SharedRuntimeEventEditor { }

	[CustomEditor(typeof(ButtonEvent), true)]
	public class ButtonEventEditor : SharedRuntimeEventEditor { }
}
#endif