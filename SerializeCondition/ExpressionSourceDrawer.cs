#if UNITY_EDITOR
using System;
using System.Reflection;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEditor;
using UnityEditorInternal;
using Object = UnityEngine.Object;

namespace SeriaLogic.Editor
{
	/// <summary>Draws the rows, the brackets and the evaluate button. The concrete drawers add the constant, the operators and the results.</summary>
	[NoAutoStaticsCleanup]
	abstract class ExpressionSourceDrawer : PropertyDrawer
	{
		protected static readonly Color errorRed = new(1f, 0.3f, 0.3f);

		const float _singleLineHeight = 18f;
		const float _spacing = 1;

		const float _indentSize = 14f;
		const float _addButtonWidth = 18f;
		const float _constantMinWidth = 70f;
		const float _constantMaxWidth = 100f;

		ExpressionSource _source;
		SerializedProperty _sourceProperty;
		ReorderableList _itemsList;
		SerializedProperty _itemsProperty;
		string _itemsPath;
		Object _itemsTarget;

		bool _clearData;
		int _startBracketIndex;
		int _endBracketIndex;

		static GUIStyle CenteredLabelStyle =>
			field ??= new(EditorStyles.label) { alignment = TextAnchor.MiddleCenter };

		protected static GUIContent AndContent => field ??= new("&", null, "AND");
		protected static GUIContent OrContent => field ??= new("|", null, "OR");

		/// <summary>Without padding, as the operator buttons are as narrow as the brackets.</summary>
		protected static GUIStyle OperationStyle => field ??= new(GUI.skin.button) { padding = new RectOffset() };

		static GUIStyle SmallButtonsStyle => field ??= new(GUI.skin.button) { fontSize = 10 };

		static GUIContent ExpandContent => field ??= new("+", null, "Expand to add complex expression.");

		// What differs between the sources -------------

		/// <summary>The name of the serialized array of rows.</summary>
		protected abstract string ItemsName { get; }
		/// <summary>What the rows are called in the header.</summary>
		protected abstract string ItemsLabel { get; }
		/// <summary>The interface the object field of the rows asks for.</summary>
		protected abstract Type ProviderType { get; }
		protected virtual float ThinEvaluateButtonWidth => 24f;

		/// <summary>The params an object of the type needs, or null if it needs none. False if the type can't be used.</summary>
		protected abstract bool TryGetParameterType(Type providerType, out Type parameterType);

		/// <returns>Whether the user changed it.</returns>
		protected abstract bool DrawConstant(Rect rect, SerializedProperty constant);
		/// <returns>Whether it was something else.</returns>
		protected abstract bool ResetConstant(SerializedProperty constant);
		/// <returns>Whether the user changed it already. A change from a menu goes through <see cref="FromMenu"/>.</returns>
		protected abstract bool DrawOperation(ExpressionSource source, int index, Rect rect, SerializedProperty operation);

		/// <summary>Whether the opening brackets have a menu on right-click, and can be useful around a single value.</summary>
		protected virtual bool HasFunctions => false;
		protected virtual string GetBracketLabel(SerializedProperty element, int bracket) => "(";
		/// <param name="bracket">The bracket to change, or -1 to add a new one.</param>
		protected virtual void ShowBracketMenu(SerializedProperty element, int bracket) { }

		/// <summary>Adds an opening bracket before the others.</summary>
		protected virtual void AddStartBracket(SerializedProperty element) =>
			element.FindPropertyRelative(nameof(ExpressionItem.startBrackets)).intValue++;

		protected virtual void RemoveStartBracket(SerializedProperty element, int bracket) =>
			element.FindPropertyRelative(nameof(ExpressionItem.startBrackets)).intValue--;

		protected abstract GUIContent GetEvaluationContent(ExpressionSource source, bool thin);
		protected virtual Color GetResultColor(ExpressionSource source, Color defaultColor) => defaultColor;
		protected virtual Color GetItemColor(ExpressionSource source, int index, Color defaultColor) => defaultColor;
		protected virtual Color GetBracketColor(ExpressionSource source, int bracketIndex, bool isStart, Color defaultColor) => defaultColor;
		/// <summary>The result of a row that has an object without params, shown in their place. Null to show nothing.</summary>
		protected virtual string GetItemResult(ExpressionSource source, int index) => null;

		// -------------

		public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
		{
			if (property?.serializedObject == null || property.serializedObject.targetObject == null)
				return;

			_source = (ExpressionSource)property.GetObjectOfProperty();
			_sourceProperty = property.Copy();
			_startBracketIndex = 0;
			_endBracketIndex = 0;
			EditorGUI.BeginProperty(position, label, property);

			_itemsProperty = property.FindPropertyRelative(ItemsName);
			EnsureAtLeastOneItem(_itemsProperty);

			if (label != null && label != GUIContent.none && !string.IsNullOrEmpty(label.text) &&
				_itemsProperty.arraySize <= 1)
				position = EditorGUI.PrefixLabel(position, label);

			_clearData = false;
			if (_itemsProperty.arraySize == 1)
			{
				Rect addButtonRect = position.SliceOut(_addButtonWidth, Side.Right);
				Rect evaluateButtonRect = position.SliceOut(ThinEvaluateButtonWidth, Side.Right);
				Rect elementRect = position;
				DrawEvaluateButton(evaluateButtonRect, thin: true);
				DrawElement(elementRect, 0, false, false);
				if (GUI.Button(addButtonRect, ExpandContent, EditorStyles.miniButton))
					AddItem(_itemsProperty);
			}
			else
			{
				Rect headerRect = new(position.x, position.y, position.width, _singleLineHeight);
				Rect foldoutRect = headerRect.SliceOut(EditorGUIUtility.labelWidth, Side.Left);
				property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, label, true);

				// Draw summary and evaluate button on the top row

				Rect evaluateButtonRect =
					headerRect.SliceOut(120, Side.Right); // Skip space for add button to keep it aligned
				DrawEvaluateButton(evaluateButtonRect, thin: false);
				EditorGUI.LabelField(headerRect, $"{_itemsProperty.arraySize} {ItemsLabel}");

				position.y += _singleLineHeight;
				if (property.isExpanded)
				{
					EnsureItemsList();
					Rect listRect = new(position.x, position.y, position.width, _itemsList.GetHeight());
					try
					{
						_itemsList.DoList(listRect);
					}
					catch (ObjectDisposedException) { }
				}
			}

			EditorGUI.EndProperty();

			if (_clearData)
			{
				ApplyAndMarkDirty(property.serializedObject);
				_source.NotifyDefinitionChanged();
			}
		}

		/// <summary>A menu calls back after OnGUI, so its changes are applied on their own.</summary>
		protected GenericMenu.MenuFunction FromMenu(Action change)
		{
			SerializedProperty property = _sourceProperty;
			return () =>
			{
				property.serializedObject.Update();
				change();
				ApplyAndMarkDirty(property.serializedObject);
				((ExpressionSource)property.GetObjectOfProperty()).NotifyDefinitionChanged();
			};
		}

		/// <summary>Adds an empty row, not a copy of the last one.</summary>
		int AddItem(SerializedProperty items)
		{
			int newIndex = items.arraySize;
			items.InsertArrayElementAtIndex(newIndex);
			SerializedProperty newElement = items.GetArrayElementAtIndex(newIndex);
			newElement.FindPropertyRelative(nameof(ExpressionItem.conditionProvider)).objectReferenceValue = null;
			newElement.FindPropertyRelative(nameof(ExpressionItem.parameterizedData)).managedReferenceValue = null;
			ResetConstant(newElement.FindPropertyRelative(nameof(SerializedConditionItem.constantValue)));
			newElement.FindPropertyRelative(nameof(SerializedConditionItem.operation)).enumValueIndex = 0;
			newElement.FindPropertyRelative(nameof(ExpressionItem.startBrackets)).intValue = 0;
			newElement.FindPropertyRelative(nameof(ExpressionItem.endBrackets)).intValue = 0;

			_clearData = true;
			return newIndex;
		}

		void EnsureItemsList()
		{
			if (_itemsProperty == null) return;

			if (_itemsProperty.arraySize <= 1)
			{
				_itemsList = null;
				return;
			}

			string propertyPath = _itemsProperty.propertyPath;
			Object target = _itemsProperty.serializedObject?.targetObject;
			bool needsRebuild = _itemsList == null
								|| string.IsNullOrEmpty(_itemsPath)
								|| _itemsTarget != target
								|| _itemsPath != propertyPath;

			if (!needsRebuild)
				return;

			_itemsPath = propertyPath;
			_itemsTarget = target;
			int arraySize = _itemsProperty.arraySize;

			_itemsList = new(_itemsProperty.serializedObject, _itemsProperty, true, false, true, true)
			{
				drawElementBackgroundCallback = (rect, index, isActive, isFocused) =>
					ReorderableList.defaultBehaviours.DrawElementBackground(rect, index, isActive, isFocused, true),
				elementHeightCallback = index => _singleLineHeight + (index == arraySize - 1 ? 0 : _spacing),
				drawElementCallback = DrawElement,
				onSelectCallback = list => _itemsList.index = list.index,
				onAddCallback = list =>
				{
					list.index = AddItem(list.serializedProperty);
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

		void DrawElement(Rect rect, int index, bool isActive, bool isFocused)
		{
			Color originalColor = GUI.color;
			int arraySize = _itemsProperty.arraySize;
			bool isOnlyItem = arraySize == 1;

			bool isOutOfRange = index < 0 || index >= arraySize;
			if (isOutOfRange) return;

			bool isLast = index == arraySize - 1;
			rect = new(rect.x, rect.y - 1, rect.width, rect.height - (isLast ? 0 : _spacing));

			SerializedProperty element = _itemsProperty.GetArrayElementAtIndex(index);
			SerializedProperty providerProp = element.FindPropertyRelative(nameof(ExpressionItem.conditionProvider));
			SerializedProperty paramDataProp = element.FindPropertyRelative(nameof(ExpressionItem.parameterizedData));
			SerializedProperty constantProp = element.FindPropertyRelative(nameof(SerializedConditionItem.constantValue));
			SerializedProperty operationProp = element.FindPropertyRelative(nameof(SerializedConditionItem.operation));
			SerializedProperty startBracketsProp = element.FindPropertyRelative(nameof(ExpressionItem.startBrackets));
			SerializedProperty endBracketsProp = element.FindPropertyRelative(nameof(ExpressionItem.endBrackets));

			bool hasParamData = paramDataProp.managedReferenceValue != null;
			bool hasProvider = providerProp.objectReferenceValue != null;

			// Handle Indents & Brackets
			if (!isOnlyItem || HasFunctions)
			{
				int indent = 0;
				int totalStartBrackets = 0;
				int totalEndBrackets = 0;
				for (int i = 0; i < arraySize; i++)
				{
					SerializedProperty previous = _itemsProperty.GetArrayElementAtIndex(i);
					int start = previous.FindPropertyRelative(nameof(ExpressionItem.startBrackets)).intValue;
					int end = previous.FindPropertyRelative(nameof(ExpressionItem.endBrackets)).intValue;
					totalStartBrackets += start;
					totalEndBrackets += end;
					if (i < index)
						indent += start - end;
				}

				indent = Mathf.Max(0, indent);

				int currentItemStartBracketCount = Mathf.Max(0, startBracketsProp.intValue);
				int currentItemEndBracketCount = Mathf.Max(0, endBracketsProp.intValue);

				string[] startLabels = new string[currentItemStartBracketCount];
				float startBracketsWidth = _indentSize; // Always show add button
				bool hasFunction = false;
				for (int i = 0; i < startLabels.Length; i++)
				{
					startLabels[i] = GetBracketLabel(element, i);
					startBracketsWidth += GetBracketWidth(startLabels[i]);
					hasFunction |= startLabels[i].Length > 1;
				}

				// Only a function makes sense around a single row
				int maxEndBrackets = indent + (hasFunction ? currentItemStartBracketCount : 0);

				int overallSurplus = totalStartBrackets - totalEndBrackets;
				// Start brackets have no limit, end brackets only if there's surplus and within indent limit
				bool canAddEndBracket = overallSurplus > 0 && currentItemEndBracketCount < maxEndBrackets;

				// Check if there are too many end brackets (more end than start)
				bool tooManyEndBrackets = overallSurplus < 0;

				float endBracketsWidth = _indentSize * (currentItemEndBracketCount + (canAddEndBracket ? 1 : 0));

				rect.SliceOut(_indentSize * indent, Side.Left, addSpace: false);
				Rect startBracketRect = rect.SliceOut(startBracketsWidth, Side.Left);
				rect.SliceOut(_indentSize * (indent - currentItemEndBracketCount + currentItemStartBracketCount),
					Side.Right,
					addSpace: false);

				Rect addBracketRect = startBracketRect.SliceOut(_indentSize, Side.Left, addSpace: false);
				if (IsRightClicked(addBracketRect))
					ShowBracketMenu(element, -1);
				else if (GUI.Button(addBracketRect, GUIContent.none))
				{
					AddStartBracket(element); // No maximum
					_clearData = true;
				}

				for (int i = 0; i < startLabels.Length; i++)
				{
					Rect bracketRect = startBracketRect.SliceOut(GetBracketWidth(startLabels[i]), Side.Left, addSpace: false);
					GUI.color = GetBracketColor(_source, _startBracketIndex++, isStart: true, originalColor);
					if (IsRightClicked(bracketRect))
						ShowBracketMenu(element, i);
					else if (GUI.Button(bracketRect, GUIContent.none))
					{
						RemoveStartBracket(element, i);
						_clearData = true;
					}

					GUI.Label(bracketRect, startLabels[i], CenteredLabelStyle);
					GUI.color = originalColor;
				}

				Rect operationRect = isOnlyItem ? default : rect.SliceOut(_indentSize, Side.Right, addSpace: false);
				Rect endBracketRect = rect.SliceOut(endBracketsWidth, Side.Right, addSpace: !isOnlyItem || endBracketsWidth > 0);

				if (!isLast && DrawOperation(_source, index, operationRect, operationProp))
					_clearData = true;

				// Draw end bracket buttons
				// Always show remove buttons if there are any end brackets, add button only if conditions are met
				int endButtonCount = currentItemEndBracketCount + (canAddEndBracket ? 1 : 0);
				for (int i = 0; i < endButtonCount; i++)
				{
					Rect bracketRect = new(endBracketRect.x + (i * _indentSize), endBracketRect.y,
						_indentSize, endBracketRect.height);
					bool isRemoveButton = i != currentItemEndBracketCount;

					if (!isRemoveButton || tooManyEndBrackets)
						GUI.color = errorRed;
					else
						GUI.color = GetBracketColor(_source, _endBracketIndex++, isStart: false, originalColor);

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

			string itemResult = hasProvider && !hasParamData ? GetItemResult(_source, index) : null;
			Rect parametersRect = hasProvider && itemResult == null
				? rect.TrySliceOutInlineRect(paramDataProp.managedReferenceValue, SideX.Right, 0.25f, true)
				: rect.SliceOut(Mathf.Clamp(rect.width * 0.25f, _constantMinWidth, _constantMaxWidth), Side.Right);

			GUI.color = GetItemColor(_source, index, originalColor);
			EditorGUI.BeginChangeCheck();
			InterfaceObjectField_Helper.DrawObjectFieldWithDropdown(rect, providerProp, ProviderType, ObjectType.Any);
			if (EditorGUI.EndChangeCheck())
				_clearData = true;
			GUI.color = originalColor;

			if (_clearData)
			{
				ApplyAndMarkDirty(_itemsProperty.serializedObject);
			}

			else if (hasProvider)
			{
				SyncParameterizedData(providerProp, paramDataProp);

				// A provider that goes missing later must not leave a forgotten constant behind.
				if (ResetConstant(constantProp))
					ApplyAndMarkDirty(_itemsProperty.serializedObject);
			}

			if (!hasProvider)
			{
				if (DrawConstant(parametersRect, constantProp))
				{
					_clearData = true;
					ApplyAndMarkDirty(_itemsProperty.serializedObject);
				}
			}
			else if (itemResult != null)
			{
				GUI.Label(parametersRect, itemResult, CenteredLabelStyle);
			}
			else if (hasParamData && paramDataProp.managedReferenceValue != null)
			{
				EditorGUI.BeginChangeCheck();
				TryDrawInline(paramDataProp, parametersRect);
				if (EditorGUI.EndChangeCheck())
				{
					_clearData = true;
					ApplyAndMarkDirty(_itemsProperty.serializedObject);
				}
			}
		}

		static float GetBracketWidth(string label) =>
			label.Length == 1 ? _indentSize : CenteredLabelStyle.CalcSize(new(label)).x + 4;

		bool IsRightClicked(Rect rect)
		{
			Event e = Event.current;
			if (!HasFunctions || e.type != EventType.MouseDown || e.button != 1 || !rect.Contains(e.mousePosition)) return false;
			e.Use();
			return true;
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
			if (managedObj is IExpressionParams id)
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

		void SyncParameterizedData(SerializedProperty providerProp, SerializedProperty parameterizedDataProp)
		{
			Object provider = providerProp.objectReferenceValue;

			// If the provider is null, make parameterizedData null too
			if (provider == null)
			{
				parameterizedDataProp.managedReferenceValue = null;
				providerProp.serializedObject.ApplyModifiedProperties();
				return;
			}

			if (!TryGetParameterType(provider.GetType(), out Type parameterType))
			{
				Debug.LogWarning($"Could not determine parameter type for {provider.GetType().Name}");
				return;
			}

			// Check if parameterizedData is missing, needless or has wrong type
			if (parameterizedDataProp.managedReferenceValue?.GetType() == parameterType) return;

			try
			{
				parameterizedDataProp.managedReferenceValue = parameterType == null ? null : Activator.CreateInstance(parameterType);
				providerProp.serializedObject.ApplyModifiedProperties();
			}
			catch (Exception ex)
			{
				Debug.LogWarning($"Failed to create instance of {parameterType?.Name}: {ex.Message}");
			}
		}

		public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
		{
			_itemsProperty = property.FindPropertyRelative(ItemsName);
			EnsureAtLeastOneItem(_itemsProperty);
			if (_itemsProperty.arraySize <= 1) return _singleLineHeight;
			if (!property.isExpanded) return _singleLineHeight;
			EnsureItemsList();
			return _singleLineHeight + (_itemsList?.GetHeight() ?? 0);
		}

		void DrawEvaluateButton(Rect rect, bool thin)
		{
			Color originalColor = GUI.color;

			if (!thin) rect.height -= 1;
			if (_source.HasEvaluated)
				GUI.color = GetResultColor(_source, originalColor);

			if (GUI.Button(rect, GetEvaluationContent(_source, thin), thin ? EditorStyles.miniButton : SmallButtonsStyle))
			{
				if (_source.HasEvaluated)
					_source.ClearEvaluationData();
				else
					_source.EvaluateBoxed();

				_itemsProperty.serializedObject.ApplyModifiedProperties();
			}

			// Restore color
			GUI.color = originalColor;
		}

		static void EnsureAtLeastOneItem(SerializedProperty itemsProperty)
		{
			if (itemsProperty == null) return;
			if (itemsProperty.arraySize > 0) return;
			itemsProperty.InsertArrayElementAtIndex(0);
			itemsProperty.serializedObject.ApplyModifiedProperties();
		}
	}
}
#endif