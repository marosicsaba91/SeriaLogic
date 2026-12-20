using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SeriaLogic
{
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "VariableScriptableObject")]
	public abstract class SharedRuntimeGlobalState<T> : ScriptableObject, IValue<T> where T : unmanaged
	{
		public bool debugLogChanged;

		T _value;

		public T Value
		{
			get => GetValue();
			set => SetValue(value);
		}

		public T GetValue() => _value;
		public void SetValue(T value)
		{
			if (EqualityComparer<T>.Default.Equals(_value, value)) return;
			SetValueWithForcedInvoke(value);
		}

		public event Action Changed;

		public void SetValueWithForcedInvoke(T value)
		{
			T oldValue = _value;
			_value = value;
			if (debugLogChanged) Debug.Log($"{name} changed from {oldValue} to {_value}", this);
			Changed?.Invoke(); 
		}

		public void ForceInvoke() => Changed?.Invoke();

		public virtual string ToNiceString() => name;
	}
}

#if UNITY_EDITOR
namespace SeriaLogic
{
	[CustomEditor(typeof(SharedRuntimeGlobalState<>), true)]
	public class SharedRuntimeGlobalStateEditor : UnityEditor.Editor
	{
		public override void OnInspectorGUI()
		{
			DrawDefaultInspector();

			object targetObject = target;
			Type targetType = targetObject.GetType();
			Type baseType = targetType.BaseType;

			// Find the ObservableSo<T> base type to get the generic argument
			while (baseType != null && (!baseType.IsGenericType || baseType.GetGenericTypeDefinition() != typeof(SharedRuntimeGlobalState<>)))
			{
				baseType = baseType.BaseType;
			}

			if (baseType == null) return;

			Type valueType = baseType.GetGenericArguments()[0];
			
			GUI.enabled = Application.isPlaying;

			if (valueType == typeof(int))
				DrawValueField<int>((val, label) => EditorGUILayout.IntField(label, val));

			else if (valueType == typeof(float))
				DrawValueField<float>((val, label) => EditorGUILayout.FloatField(label, val));

			else if (valueType == typeof(bool))
				DrawValueField<bool>((val, label) => EditorGUILayout.Toggle(label, val));

			else if (valueType.IsEnum)
				DrawEnumValueField(valueType);

			GUI.enabled = true;
		}

		void DrawEnumValueField(Type enumType)
		{
			System.Reflection.PropertyInfo valueProperty = target.GetType().GetProperty("Value");
			if (valueProperty == null || valueProperty.PropertyType != enumType) return;

			Enum currentValue = (Enum)valueProperty.GetValue(target);

			EditorGUI.BeginChangeCheck();
			Enum newValue = EditorGUILayout.EnumPopup("Value", currentValue);
			if (!EditorGUI.EndChangeCheck()) return;

			Undo.RecordObject(target, "Change observable value");
			valueProperty.SetValue(target, newValue);
			EditorUtility.SetDirty(target);
		}

		void DrawValueField<T>(Func<T, string, T> drawFunc) where T : unmanaged
		{
			SharedRuntimeGlobalState<T> observable = (SharedRuntimeGlobalState<T>)target;
			EditorGUI.BeginChangeCheck();
			T newValue = drawFunc(observable.GetValue(), "Value");
			if (EditorGUI.EndChangeCheck())
			{
				observable.SetValue(newValue);
				EditorUtility.SetDirty(target);
			}
		}
	}
}
#endif
