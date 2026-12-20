#if UNITY_EDITOR

using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace SeriaLogic.Editor
{
	[CustomEditor(typeof(AutoStateMachine))]
	public class AutoStateMachineEditor : UnityEditor.Editor
	{
		ReorderableList _statesList;
		SerializedProperty _states;

		void OnEnable()
		{
			_states = serializedObject.FindProperty(nameof(AutoStateMachine.states));
			_statesList = new(serializedObject, _states, true, false, true, true)
			{
				elementHeightCallback = GetElementHeight,
				drawElementCallback = DrawElement
			};
		}

		public override void OnInspectorGUI()
		{
			// Draw Script field
			EditorGUI.BeginDisabledGroup(true);
			EditorGUILayout.ObjectField("Script", MonoScript.FromMonoBehaviour((AutoStateMachine)target),
				typeof(AutoStateMachine), false);
			EditorGUI.EndDisabledGroup();

			serializedObject.Update();
			EditorGUILayout.PropertyField(serializedObject.FindProperty(nameof(AutoStateMachine.evaluationMode)));
			_statesList?.DoLayoutList();
			serializedObject.ApplyModifiedProperties();
		}

		const float labelWidth = 100;
		const float spacing = 10;

		float GetElementHeight(int index)
		{
			if (_states == null || index < 0 || index >= _states.arraySize)
				return EditorGUIUtility.singleLineHeight + spacing;

			SerializedProperty element = _states.GetArrayElementAtIndex(index);
			SerializedProperty stateConditionProperty = element.FindPropertyRelative("stateCondition");
			float stateConditionHeight = EditorGUI.GetPropertyHeight(stateConditionProperty, true);
			bool isLastElement = index == _states.arraySize - 1;
			return EditorGUIUtility.singleLineHeight + stateConditionHeight +
			       (isLastElement ? 0 : +spacing);
		}

		void DrawElement(Rect rect, int index, bool isActive, bool isFocused)
		{
			if (_states == null || index < 0 || index >= _states.arraySize)
				return;

			AutoStateMachine stateMachine = (AutoStateMachine)target;
			bool isCurrent = stateMachine != null && stateMachine.Value == index + 1;

			GUIStyle stateLabelStyle = isCurrent
				? new(EditorStyles.label) { fontStyle = FontStyle.Bold }
				: EditorStyles.label;

			Rect headerRect = rect.SliceOut(EditorGUIUtility.singleLineHeight, Side.Top);
			Rect labelRect = headerRect.SliceOut(labelWidth, Side.Left);

			Color defaultColor = GUI.color;
			if (isCurrent)
				GUI.color = new Color(0.75f, 0.85f, 0.5f, 1f);
			EditorGUI.LabelField(labelRect, $"{(isCurrent ? "✅ STATE" : "State")} {index + 1}", stateLabelStyle);
			GUI.color = defaultColor;

			SerializedProperty element = _states.GetArrayElementAtIndex(index);
			SerializedProperty nameProperty = element.FindPropertyRelative(nameof(AutoState.stateName));
			EditorGUI.PropertyField(headerRect, nameProperty, GUIContent.none);

			SerializedProperty conditionProperty = element.FindPropertyRelative(nameof(AutoState.stateCondition));
			float labelWidthTemp = EditorGUIUtility.labelWidth;
			EditorGUIUtility.labelWidth = labelWidth;
			float stateConditionHeight = EditorGUI.GetPropertyHeight(conditionProperty, true);
			Rect conditionRect = rect.SliceOut(stateConditionHeight, Side.Top);
			EditorGUI.PropertyField(conditionRect, conditionProperty);
			EditorGUIUtility.labelWidth = labelWidthTemp;
		}
	}
}
#endif