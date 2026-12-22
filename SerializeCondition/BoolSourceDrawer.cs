#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEditor;
using UnityEditorInternal;
using Object = UnityEngine.Object;

namespace SeriaLogic.Editor
{
	[NoAutoStaticsCleanup]
	[CustomPropertyDrawer(typeof(BoolSource))]
	partial class BoolSourceDrawer : PropertyDrawer
	{
		[AutoStaticsCleanup] static GUIContent _evaluationIcon;

		static readonly Color _errorRed = new(1f, 0.3f, 0.3f);
		static readonly Color _evaluatedFalseRed = new(1f, 0.7f, 0.6f);
		static readonly Color _evaluatedTrueGreen = new(0.9f, 0.95f, 0.6f);

		const float _singleLineHeight = 18f;
		const float _spacing = 1;

		const float _operationButtonWidth = 40f;
		const float _indentSize = 14f;
		const float _addButtonWidth = 18f;
		const float _evaluateButtonWidth = 24f;
		const float _constantMinWidth = 70f;
		const float _constantMaxWidth = 100f;

		BoolSource _boolSource;
		ReorderableList _conditionsList;
		SerializedProperty _conditionsProperty;
		string _conditionsPath;
		Object _conditionsTarget;

		bool _clearData;
		int _startBracketIndex;
		int _endBracketIndex;

		Color GetStartBracketColor(Color defaultColor) => GetBracketColor(defaultColor, ref _startBracketIndex,
			_boolSource.startBracketsEvaluations);

		Color GetEndBracketColor(Color defaultColor) => GetBracketColor(defaultColor, ref _endBracketIndex,
			_boolSource.endBracketsEvaluations);

		static Color GetBracketColor(Color defaultColor, ref int index, List<Evaluation> evaluations)
		{
			if (evaluations.Count <= index) return defaultColor;
			Evaluation bracketEval = evaluations[index];
			Color color = bracketEval switch
			{
				Evaluation.True => _evaluatedTrueGreen,
				Evaluation.False => _evaluatedFalseRed,
				_ => defaultColor
			};
			index++;
			return color;
		}

		static GUIStyle CenteredLabelStyle =>
			field ??= new(EditorStyles.label) { alignment = TextAnchor.MiddleCenter };

		static GUIStyle SmallButtonsStyle => field ??= new(GUI.skin.button) { fontSize = 10 };

		static GUIContent EvaluationIcon => _evaluationIcon ??= new("▶︎", null, "Evaluate condition.");
		static GUIContent EvaluatedTrueIcon => field ??= new("✔", null, "Evaluated to TRUE.");
		static GUIContent EvaluatedFalseIcon => field ??= new("❌", null, "Evaluated to FALSE.");

		static GUIContent EvaluationFullContent =>
			field ??= new("▶︎ Not evaluated", null, "Click to evaluate.");

		static GUIContent EvaluatedTrueFullContent =>
			field ??= new("✔ Evaluated to TRUE", null, "Click to remove result.");

		static GUIContent EvaluatedFalseFullContent =>
			field ??= new("❌ Evaluated to FALSE", null, "Click to remove result.");

		static GUIContent ExpandContent => field ??= new("+", null, "Expand to add complex condition.");

		public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
		{
			if (property?.serializedObject == null || property.serializedObject.targetObject == null)
				return;

			_boolSource = property.GetObjectOfProperty() as BoolSource;
			_endBracketIndex = 0;
			EditorGUI.BeginProperty(position, label, property);

			_conditionsProperty = property.FindPropertyRelative(nameof(BoolSource.conditions));
			EnsureAtLeastOneCondition(_conditionsProperty);

			if (label != null && label != GUIContent.none && !string.IsNullOrEmpty(label.text) &&
				_conditionsProperty.arraySize <= 1)
				position = EditorGUI.PrefixLabel(position, label);

			_clearData = false;
			if (_conditionsProperty.arraySize == 1)
			{
				Rect addButtonRect = position.SliceOut(_addButtonWidth, Side.Right);
				Rect evaluateButtonRect = position.SliceOut(_evaluateButtonWidth, Side.Right);
				Rect elementRect = position;
				DrawEvaluateButton(_boolSource, evaluateButtonRect, thin: true);
				DrawConditionElement(elementRect, 0, false, false);
				if (GUI.Button(addButtonRect, ExpandContent, EditorStyles.miniButton))
				{
					int newIndex = _conditionsProperty.arraySize;
					_conditionsProperty.InsertArrayElementAtIndex(newIndex);
					SerializedProperty newElement = _conditionsProperty.GetArrayElementAtIndex(newIndex);
					newElement.FindPropertyRelative(nameof(SerializedConditionItem.conditionProvider))
							.objectReferenceValue =
						null;
					newElement.FindPropertyRelative(nameof(SerializedConditionItem.parameterizedData))
							.managedReferenceValue =
						null;
					newElement.FindPropertyRelative(nameof(SerializedConditionItem.constantValue)).boolValue = false;
					newElement.FindPropertyRelative(nameof(SerializedConditionItem.operation)).enumValueIndex = 0;
					newElement.FindPropertyRelative(nameof(SerializedConditionItem.startBrackets)).intValue = 0;
					newElement.FindPropertyRelative(nameof(SerializedConditionItem.endBrackets)).intValue = 0;

					_clearData = true;
				}


				if (_clearData)
					_boolSource?.ClearEvaluationData();
			}
			else
			{
				Rect headerRect = new(position.x, position.y, position.width, _singleLineHeight);
				Rect foldoutRect = headerRect.SliceOut(EditorGUIUtility.labelWidth, Side.Left);
				property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, label, true);

				// Draw summary and evaluate button on the top row

				Rect evaluateButtonRect =
					headerRect.SliceOut(120, Side.Right); // Skip space for add button to keep it aligned
				DrawEvaluateButton(_boolSource, evaluateButtonRect, thin: false);
				EditorGUI.LabelField(headerRect, $"{_conditionsProperty.arraySize} inner conditions");

				position.y += _singleLineHeight;
				if (property.isExpanded)
				{
					EnsureConditionsList();
					Rect listRect = new(position.x, position.y, position.width, _conditionsList.GetHeight());
					try
					{
						_conditionsList.DoList(listRect);
					}
					catch (ObjectDisposedException) { }
				}
			}

			EditorGUI.EndProperty();

			if (_clearData)
			{
				ApplyAndMarkDirty(property.serializedObject);
				_boolSource?.NotifyDefinitionChanged();
			}
		}

		void EnsureConditionsList()
		{
			if (_conditionsProperty == null) return;

			if (_conditionsProperty.arraySize <= 1)
			{
				_conditionsList = null;
				return;
			}

			string propertyPath = _conditionsProperty.propertyPath;
			Object target = _conditionsProperty.serializedObject?.targetObject;
			bool needsRebuild = _conditionsList == null
								|| string.IsNullOrEmpty(_conditionsPath)
								|| _conditionsTarget != target
								|| _conditionsPath != propertyPath;

			if (!needsRebuild)
				return;

			_conditionsPath = propertyPath;
			_conditionsTarget = target;
			int arraySize = _conditionsProperty.arraySize;

			_conditionsList = new(_conditionsProperty.serializedObject, _conditionsProperty, true, false, true, true)
			{
				drawElementBackgroundCallback = (rect, index, isActive, isFocused) =>
					ReorderableList.defaultBehaviours.DrawElementBackground(rect, index, isActive, isFocused, true),
				elementHeightCallback = index => _singleLineHeight + (index == arraySize - 1 ? 0 : _spacing),
				drawElementCallback = DrawConditionElement,
				onSelectCallback = list => _conditionsList.index = list.index,
				onAddCallback = list =>
				{
					// Create a completely new item instead of copying the last one
					int newIndex = list.serializedProperty.arraySize;
					list.serializedProperty.InsertArrayElementAtIndex(newIndex);
					SerializedProperty newElement = list.serializedProperty.GetArrayElementAtIndex(newIndex);

					// Clear all fields to ensure it's a fresh instance
					newElement.FindPropertyRelative(nameof(SerializedConditionItem.conditionProvider))
							.objectReferenceValue =
						null;
					newElement.FindPropertyRelative(nameof(SerializedConditionItem.parameterizedData))
							.managedReferenceValue =
						null;
					newElement.FindPropertyRelative(nameof(SerializedConditionItem.constantValue)).boolValue = false;
					newElement.FindPropertyRelative(nameof(SerializedConditionItem.operation)).enumValueIndex = 0;
					newElement.FindPropertyRelative(nameof(SerializedConditionItem.startBrackets)).intValue = 0;
					newElement.FindPropertyRelative(nameof(SerializedConditionItem.endBrackets)).intValue = 0;

					list.index = newIndex;
					_clearData = true;
					list.serializedProperty.serializedObject.ApplyModifiedProperties();
				},
				onRemoveCallback = list =>
				{
					ReorderableList.defaultBehaviours.DoRemoveButton(list);
					_clearData = true;
					list.serializedProperty.serializedObject.ApplyModifiedProperties();
				},
				onReorderCallback = list =>
				{
					_clearData = true;
					list.serializedProperty.serializedObject.ApplyModifiedProperties();
				}
			};
		}

		void DrawConditionElement(Rect rect, int index, bool isActive, bool isFocused)
		{
			Color originalColor = GUI.color;
			int arraySize = _conditionsProperty.arraySize;
			bool isOnlyCondition = arraySize == 1;

			bool isOutOfRange = index < 0 || index >= arraySize;
			if (isOutOfRange) return;

			bool isLast = index == arraySize - 1;
			rect = new(rect.x, rect.y - 1, rect.width, rect.height - (isLast ? 0 : _spacing));

			SerializedProperty element = _conditionsProperty.GetArrayElementAtIndex(index);
			SerializedConditionItem conditionItem = _boolSource.conditions[index];
			SerializedProperty conditionProviderProp =
				element.FindPropertyRelative(nameof(SerializedConditionItem.conditionProvider));
			SerializedProperty paramDataProp =
				element.FindPropertyRelative(nameof(SerializedConditionItem.parameterizedData));
			SerializedProperty constantProp = element.FindPropertyRelative(nameof(SerializedConditionItem.constantValue));
			SerializedProperty operationProp = element.FindPropertyRelative(nameof(SerializedConditionItem.operation));
			SerializedProperty startBracketsProp =
				element.FindPropertyRelative(nameof(SerializedConditionItem.startBrackets));
			SerializedProperty endBracketsProp =
				element.FindPropertyRelative(nameof(SerializedConditionItem.endBrackets));


			bool hasParamData = paramDataProp.managedReferenceValue != null;
			bool hasProvider = conditionProviderProp.objectReferenceValue != null;

			// Handle Indents & Brackets
			if (!isOnlyCondition)
			{
				int indent = 0;
				int totalStartBrackets = 0;
				int totalEndBrackets = 0;
				for (int i = 0; i < arraySize; i++)
				{
					SerializedProperty previous = _conditionsProperty.GetArrayElementAtIndex(i);
					int start = previous.FindPropertyRelative(nameof(SerializedConditionItem.startBrackets)).intValue;
					int end = previous.FindPropertyRelative(nameof(SerializedConditionItem.endBrackets)).intValue;
					totalStartBrackets += start;
					totalEndBrackets += end;
					if (i < index)
						indent += start - end;
				}

				indent = Mathf.Max(0, indent);

				int currentItemStartBracketCount = Mathf.Max(0, startBracketsProp.intValue);
				int currentItemEndBracketCount = Mathf.Max(0, endBracketsProp.intValue);
				int maxEndBrackets = indent;

				int overallSurplus = totalStartBrackets - totalEndBrackets;
				// Start brackets have no limit, end brackets only if there's surplus and within indent limit
				bool canAddEndBracket = overallSurplus > 0 && currentItemEndBracketCount < maxEndBrackets;

				// Check if there are too many end brackets (more end than start)
				bool tooManyEndBrackets = overallSurplus < 0;

				float startBracketsWidth = _indentSize * (currentItemStartBracketCount + 1); // Always show add button
				float endBracketsWidth = _indentSize * (currentItemEndBracketCount + (canAddEndBracket ? 1 : 0));

				rect.SliceOut(_indentSize * indent, Side.Left, addSpace: false);
				Rect startBracketRect = rect.SliceOut(startBracketsWidth, Side.Left);
				rect.SliceOut(_indentSize * (indent - currentItemEndBracketCount + currentItemStartBracketCount),
					Side.Right,
					addSpace: false);

				int startButtonCount = currentItemStartBracketCount + 1; // Always show add button
				for (int i = 0; i < startButtonCount; i++)
				{
					Rect bracketRect = new(startBracketRect.x + (i * _indentSize), startBracketRect.y,
						_indentSize, startBracketRect.height);

					bool isRemoveButton = i != 0; // Add button is first now
					if (isRemoveButton)
					{
						GUI.color = GetStartBracketColor(originalColor);
						if (GUI.Button(bracketRect, GUIContent.none))
						{
							startBracketsProp.intValue = Mathf.Max(0, currentItemStartBracketCount - 1);
							_clearData = true;
						}

						GUI.Label(bracketRect, "(", CenteredLabelStyle);
						GUI.color = originalColor;
					}
					else if (GUI.Button(bracketRect, GUIContent.none))
					{
						startBracketsProp.intValue = currentItemStartBracketCount + 1; // No maximum
						_clearData = true;
					}
				}

				Rect operationRect = rect.SliceOut(_operationButtonWidth, Side.Right, addSpace: false);
				Rect endBracketRect = rect.SliceOut(endBracketsWidth, Side.Right);

				if (index < _conditionsProperty.arraySize - 1) // Not last condition
				{
					BooleanOperation operation = (BooleanOperation)operationProp.enumValueIndex;
					if (GUI.Button(operationRect, operation.ToString().ToUpper()))
					{
						operationProp.enumValueIndex = operation == BooleanOperation.Or
							? (int)BooleanOperation.And
							: (int)BooleanOperation.Or;
						_clearData = true;
					}
				}

				// Draw end bracket buttons
				// Always show remove buttons if there are any end brackets, add button only if conditions are met
				int endButtonCount = currentItemEndBracketCount + (canAddEndBracket ? 1 : 0);
				for (int i = 0; i < endButtonCount; i++)
				{
					Rect bracketRect = new(endBracketRect.x + (i * _indentSize), endBracketRect.y,
						_indentSize, endBracketRect.height);
					bool isRemoveButton = i != currentItemEndBracketCount;

					if (!isRemoveButton || tooManyEndBrackets)
						GUI.color = _errorRed;
					else if (isRemoveButton)
						GUI.color = GetEndBracketColor(originalColor);

					if (GUI.Button(bracketRect, GUIContent.none))
					{
						endBracketsProp.intValue = !isRemoveButton
							? Mathf.Min(currentItemEndBracketCount + 1, maxEndBrackets)
							: Mathf.Max(0, currentItemEndBracketCount - 1);
						_clearData = true;
					}

					GUI.color = originalColor;

					if (isRemoveButton)
						GUI.Label(bracketRect, ")", CenteredLabelStyle);
				}
			}



			Rect parametersRect = hasProvider
				? rect.TrySliceOutInlineRect(paramDataProp.managedReferenceValue, SideX.Right, 0.25f, true)
				: rect.SliceOut(Mathf.Clamp(rect.width * 0.25f, _constantMinWidth, _constantMaxWidth), Side.Right);


			Color evaluationColor = conditionItem.LastEvaluationResult == Evaluation.Non ? originalColor :
				conditionItem.LastEvaluationResult == Evaluation.True ? _evaluatedTrueGreen : _evaluatedFalseRed;
			GUI.color = evaluationColor;
			EditorGUI.BeginChangeCheck();
			InterfaceObjectField_Helper.DrawObjectFieldWithDropdown(rect, conditionProviderProp, typeof(IParameterizedCondition), ObjectType.Any);
			if (EditorGUI.EndChangeCheck())
				_clearData = true;
			GUI.color = originalColor;

			if (_clearData)
			{
				ApplyAndMarkDirty(_conditionsProperty.serializedObject);
			}

			else if (hasProvider)
			{
				SyncParameterizedData(conditionProviderProp, paramDataProp);

				// A provider that goes missing later must not leave a forgotten TRUE behind.
				if (constantProp.boolValue)
				{
					constantProp.boolValue = false;
					ApplyAndMarkDirty(_conditionsProperty.serializedObject);
				}
			}

			if (!hasProvider)
			{
				if (GUI.Button(parametersRect, constantProp.boolValue ? "TRUE" : "FALSE"))
				{
					constantProp.boolValue = !constantProp.boolValue;
					_clearData = true;
					ApplyAndMarkDirty(_conditionsProperty.serializedObject);
				}
			}
			else if (hasParamData && paramDataProp.managedReferenceValue != null)
			{
				EditorGUI.BeginChangeCheck();
				TryDrawInline(paramDataProp, parametersRect);
				if (EditorGUI.EndChangeCheck())
				{
					_clearData = true;
					ApplyAndMarkDirty(_conditionsProperty.serializedObject);
				}
			}
		}

		void TryDrawInline(SerializedProperty property, Rect rect)
		{
			if (property == null) return;
			object managedObj = property.managedReferenceValue;
			if (managedObj == null)
			{
				EditorGUI.PropertyField(rect, property, GUIContent.none);
				return;
			}
			if (managedObj is IConditionParams id)
			{
				Object targetObject = property.serializedObject?.targetObject;
				if (targetObject != null)
					Undo.RecordObject(targetObject, "Edit inline parameter data");

				EditorGUI.BeginChangeCheck();
				id.Draw(rect);
				if (EditorGUI.EndChangeCheck())
				{
					property.managedReferenceValue = managedObj;
					property.serializedObject?.ApplyModifiedProperties();
					if (targetObject != null)
					{
						EditorUtility.SetDirty(targetObject);
						if (PrefabUtility.IsPartOfPrefabInstance(targetObject))
							PrefabUtility.RecordPrefabInstancePropertyModifications(targetObject);
					}
				}
				return;
			}

			Type paramType = managedObj.GetType();
			FieldInfo[] allFields = paramType.GetFields(BindingFlags.Public | BindingFlags.Instance);
			float spacing = EditorGUIUtility.standardVerticalSpacing;
			float fieldWidth = (rect.width - (allFields.Length - 1) * spacing) / allFields.Length;
			foreach (FieldInfo field in allFields)
			{
				SerializedProperty prop = property.FindPropertyRelative(field.Name);
				EditorGUI.PropertyField(rect.SliceOut(fieldWidth, Side.Left), prop, GUIContent.none);
			}
		}

		
		static void ApplyAndMarkDirty(SerializedObject serializedObject)
		{
			if (serializedObject == null) return;
			serializedObject.ApplyModifiedProperties();
			Object targetObject = serializedObject.targetObject;
			if (targetObject == null) return;

			EditorUtility.SetDirty(targetObject);
			if (PrefabUtility.IsPartOfPrefabInstance(targetObject))
				PrefabUtility.RecordPrefabInstancePropertyModifications(targetObject);
		}

		static void SyncParameterizedData(SerializedProperty conditionProviderProp, SerializedProperty parameterizedDataProp)
		{
			Object provider = conditionProviderProp.objectReferenceValue;

			// If conditionProvider is null, make parameterizedData null too
			if (provider == null)
			{
				parameterizedDataProp.managedReferenceValue = null;
				conditionProviderProp.serializedObject.ApplyModifiedProperties();
				return;
			}

			Type parameterType = ExtractParameterType(provider.GetType());
			if (parameterType == null)
			{
				Debug.LogWarning($"Could not determine parameter type for {provider.GetType().Name}");
				return;
			}

			// Check if parameterizedData is null or has wrong type
			object currentData = parameterizedDataProp.managedReferenceValue;

			if (currentData == null || currentData.GetType() != parameterType)
			{
				// Create a new instance of the correct parameter type
				try
				{
					object newInstance = Activator.CreateInstance(parameterType);
					parameterizedDataProp.managedReferenceValue = newInstance;
					conditionProviderProp.serializedObject.ApplyModifiedProperties();
				}
				catch (Exception ex)
				{
					Debug.LogWarning($"Failed to create instance of {parameterType.Name}: {ex.Message}");
				}
			}
		}

		/// <summary>The params of the type's own IParameterizedCondition&lt;T&gt;, else those of its state type (enum, float, int, bool in this order), or null.</summary>
		internal static Type ExtractParameterType(Type providerType)
		{
			Type[] interfaces = providerType.GetInterfaces();
			Type own = GenericArguments(typeof(IParameterizedCondition<>)).FirstOrDefault();
			if (own != null) return own;

			Type[] states = GenericArguments(typeof(IValue<>)).ToArray();
			if (states.FirstOrDefault(t => t.IsEnum) is { } enumType) return typeof(EnumCondition<>).MakeGenericType(enumType);
			if (states.Contains(typeof(float))) return typeof(ConditionParams_Float);
			if (states.Contains(typeof(int))) return typeof(ConditionParams_Int);
			return states.Contains(typeof(bool)) ? typeof(ConditionParams_Bool) : null;

			IEnumerable<Type> GenericArguments(Type definition) => interfaces
				.Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == definition)
				.Select(i => i.GetGenericArguments()[0]);
		}

		public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
		{
			_conditionsProperty = property.FindPropertyRelative(nameof(BoolSource.conditions));
			EnsureAtLeastOneCondition(_conditionsProperty);
			if (_conditionsProperty.arraySize <= 1) return _singleLineHeight;
			if (!property.isExpanded) return _singleLineHeight;
			EnsureConditionsList();
			return _singleLineHeight + (_conditionsList?.GetHeight() ?? 0);
		}

		void DrawEvaluateButton(BoolSource condition, Rect rect, bool thin)
		{
			if (_conditionsProperty == null || _conditionsProperty.arraySize == 0)
				return;

			Color originalColor = GUI.color;

			GUIContent evaluationContent;
			GUIStyle buttonStyle;
			if (thin)
			{
				buttonStyle = EditorStyles.miniButton;
				evaluationContent =
					!condition.HasEvaluated ? EvaluationIcon :
					condition.LastEvaluationResult ? EvaluatedTrueIcon : EvaluatedFalseIcon;
			}
			else
			{
				rect.height -= 1;
				buttonStyle = SmallButtonsStyle;

				evaluationContent =
					!condition.HasEvaluated ? EvaluationFullContent :
					condition.LastEvaluationResult ? EvaluatedTrueFullContent : EvaluatedFalseFullContent;
			}

			if (condition.HasEvaluated)
				GUI.color = condition.LastEvaluationResult ? _evaluatedTrueGreen : _evaluatedFalseRed;

			if (GUI.Button(rect, evaluationContent, buttonStyle))
			{
				if (condition.HasEvaluated)
					condition.ClearEvaluationData();
				else
					condition.Evaluate();

				_conditionsProperty.serializedObject.ApplyModifiedProperties();
			}

			// Restore color
			GUI.color = originalColor;
		}


		static void EnsureAtLeastOneCondition(SerializedProperty conditionsProperty)
		{
			if (conditionsProperty == null) return;
			if (conditionsProperty.arraySize > 0) return;
			conditionsProperty.InsertArrayElementAtIndex(0);
			conditionsProperty.serializedObject.ApplyModifiedProperties();
		}
	}
}
#endif
