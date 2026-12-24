#if UNITY_EDITOR
using System;
using System.Collections.Generic;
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
	[CustomPropertyDrawer(typeof(IntSource))]
	[CustomPropertyDrawer(typeof(FloatSource))]
	class ExpressionSourceDrawer : PropertyDrawer
	{
		// These tint the controls, which are bright in the light skin
		static Color ErrorRed => EditorGUIUtility.isProSkin ? new(1f, 0.5f, 0.47f) : new(1f, 0.7f, 0.67f);
		static Color EvaluatedGreen => EditorGUIUtility.isProSkin ? new(0.55f, 0.95f, 0.65f) : new(0.68f, 0.93f, 0.72f);
		static Color ConstantYellow => EditorGUIUtility.isProSkin ? new(1f, 0.88f, 0.5f) : new(1f, 0.94f, 0.68f);
		static Color HoveredBlue => EditorGUIUtility.isProSkin ? new(0.5f, 0.75f, 1f) : new(0.7f, 0.85f, 1f);

		const float _singleLineHeight = 18f;
		const float _verticalSpacing = 1;
		const float _spacing = IExpressionParams.Spacing;

		const float _buttonWidth = 20f; // Of types, operators and brackets
		const float _indentSize = _buttonWidth + _spacing;
		const float _addButtonWidth = 18f;
		const float _constantMinWidth = 70f;
		const float _constantMaxWidth = 100f;
		const float _statusWidth = 200f;

		// In the order of Operator. The menu has a U+2215 and a U+FF06, as it could take the usual ones for commands.
		static readonly string[] _operatorLabels = ["|", "&", "+", "-", "×", "/", "%", "^", "=", "≠", ">", "<", "≥", "≤", ",", "?", ":"];
		static readonly string[] _operatorNames =
		[
			"Or", "And", "Add", "Subtract", "Multiply", "Divide", "Modulo", "Power",
			"Equal", "Not equal", "Greater", "Less", "Greater or equal", "Less or equal", "Next value", "Then", "Else"
		];

		ExpressionSource _source;
		ExpressionCheck _check;
		SerializedProperty _sourceProperty;
		ReorderableList _itemsList;
		SerializedProperty _itemsProperty;
		string _itemsPath;
		Object _itemsTarget;

		bool _clearData;
		int _startBracketIndex;
		int _endBracketIndex;

		// The window that is drawn is internal in Unity
		static readonly PropertyInfo _currentView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GUIView")
			?.GetProperty("current", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		static readonly PropertyInfo _actualView = typeof(EditorWindow).Assembly.GetType("UnityEditor.HostView")
			?.GetProperty("actualView", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

		readonly List<int> _pairs = new(); // The index of the start bracket for every end bracket, or -1
		int _mouseOverBracket; // A start bracket and its pair have the index of the start bracket
		int _hoveredBracket = -1; // From the last repaint, as the pair can be drawn before the one under the mouse
		bool _isRepaintPlanned;
		string _hoveredPath; // The elements of an array have the same drawer

		static GUIStyle CenteredLabelStyle =>
			field ??= new(EditorStyles.label) { alignment = TextAnchor.MiddleCenter };

		/// <summary>Without padding, as these buttons are narrow.</summary>
		static GUIStyle NarrowButtonStyle => field ??= new(GUI.skin.button) { padding = new RectOffset() };

		static GUIStyle SmallButtonsStyle => field ??= new(GUI.skin.button) { fontSize = 10 };

		static GUIContent ExpandContent => field ??= new("+", null, "Expand to add complex expression.");

		public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
		{
			if (property?.serializedObject == null || property.serializedObject.targetObject == null)
				return;

			_source = (ExpressionSource)property.GetObjectOfProperty();
			_sourceProperty = property.Copy();
			_startBracketIndex = 0;
			_endBracketIndex = 0;
			_mouseOverBracket = -1;
			EditorGUI.BeginProperty(position, label, property);

			_itemsProperty = property.FindPropertyRelative(nameof(ExpressionSource.items));
			EnsureAtLeastOneItem();
			ReplaceSavedNegations();
			FindPairs();
			_check = _source.Check();
			for (int i = 0; i < _source.items.Length; i++)
				if (!IsUsable(_source.items[i].conditionProvider)) _check.Rows.Add(i);

			if (label != null && label != GUIContent.none && !string.IsNullOrEmpty(label.text) &&
				_itemsProperty.arraySize <= 1)
				position = EditorGUI.PrefixLabel(position, label);

			_clearData = false;
			if (_itemsProperty.arraySize == 1)
			{
				Rect addButtonRect = position.SliceOut(_addButtonWidth, _spacing, Side.Right);
				Rect evaluateButtonRect = position.SliceOut(_source.LastResult.IsValid ? 50 : 24, _spacing, Side.Right);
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

				Rect evaluateButtonRect = headerRect.SliceOut(Mathf.Min(_statusWidth, headerRect.width), _spacing, Side.Right);
				DrawEvaluateButton(evaluateButtonRect, thin: false);
				EditorGUI.LabelField(headerRect, $"{_itemsProperty.arraySize} rows");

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

			if (Event.current.type is EventType.Repaint or EventType.MouseMove) UpdateHoveredBracket();

			if (_clearData)
			{
				ApplyAndMarkDirty(property.serializedObject);
				_source.NotifyDefinitionChanged();
			}
		}

		/// <summary>A menu calls back after OnGUI, so its changes are applied on their own.</summary>
		Action FromMenu(Action change)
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
			newElement.FindPropertyRelative(nameof(ExpressionRow.conditionProvider)).objectReferenceValue = null;
			newElement.FindPropertyRelative(nameof(ExpressionRow.parameterizedData)).managedReferenceValue = null;
			newElement.FindPropertyRelative(nameof(ExpressionRow.type)).intValue = (int)_source.ValueType;
			newElement.FindPropertyRelative(nameof(ExpressionRow.enumType)).stringValue = "";
			newElement.FindPropertyRelative(nameof(ExpressionRow.constantValue)).doubleValue = 0;
			newElement.FindPropertyRelative(nameof(ExpressionRow.startBrackets)).intValue = 0;
			newElement.FindPropertyRelative(nameof(ExpressionRow.endBrackets)).intValue = 0;
			newElement.FindPropertyRelative(nameof(ExpressionRow.startFunctions)).arraySize = 0;

			Operator defaultOperator = _source.ValueType == ResultType.Bool ? Operator.Or : Operator.Add;
			newElement.FindPropertyRelative(nameof(ExpressionRow.operation)).intValue = (int)defaultOperator;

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
				elementHeightCallback = index => _singleLineHeight + (index == arraySize - 1 ? 0 : _verticalSpacing),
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
					if (list.serializedProperty.arraySize == 1) CleanBrackets(list.serializedProperty.GetArrayElementAtIndex(0));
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
			rect = new(rect.x, rect.y - 1, rect.width, rect.height - (isLast ? 0 : _verticalSpacing));

			SerializedProperty element = _itemsProperty.GetArrayElementAtIndex(index);
			SerializedProperty providerProp = element.FindPropertyRelative(nameof(ExpressionRow.conditionProvider));
			SerializedProperty paramDataProp = element.FindPropertyRelative(nameof(ExpressionRow.parameterizedData));
			SerializedProperty typeProp = element.FindPropertyRelative(nameof(ExpressionRow.type));
			SerializedProperty constantProp = element.FindPropertyRelative(nameof(ExpressionRow.constantValue));
			SerializedProperty operationProp = element.FindPropertyRelative(nameof(ExpressionRow.operation));
			SerializedProperty startBracketsProp = element.FindPropertyRelative(nameof(ExpressionRow.startBrackets));
			SerializedProperty endBracketsProp = element.FindPropertyRelative(nameof(ExpressionRow.endBrackets));

			bool hasProvider = providerProp.objectReferenceValue != null;

			// Handle Indents & Brackets
			{
				int indent = 0;
				int totalStartBrackets = 0;
				int totalEndBrackets = 0;
				for (int i = 0; i < arraySize; i++)
				{
					SerializedProperty previous = _itemsProperty.GetArrayElementAtIndex(i);
					int start = previous.FindPropertyRelative(nameof(ExpressionRow.startBrackets)).intValue;
					int end = previous.FindPropertyRelative(nameof(ExpressionRow.endBrackets)).intValue;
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
					startBracketsWidth += GetBracketWidth(startLabels[i]) + _spacing;
					hasFunction |= startLabels[i].Length > 1;
				}

				// Only a function makes sense around a single row
				int maxEndBrackets = indent + (hasFunction ? currentItemStartBracketCount : 0);

				int overallSurplus = totalStartBrackets - totalEndBrackets;
				// Start brackets have no limit, end brackets only if there's surplus and within indent limit
				bool canAddEndBracket = overallSurplus > 0 && currentItemEndBracketCount < maxEndBrackets;

				// Check if there are too many end brackets (more end than start)
				bool tooManyEndBrackets = overallSurplus < 0;

				int endButtonCount = currentItemEndBracketCount + (canAddEndBracket ? 1 : 0);

				rect.SliceOut(_indentSize * indent, Side.Left, addSpace: false);
				Rect startBracketRect = rect.SliceOut(startBracketsWidth, Side.Left, addSpace: false);
				rect.SliceOut(_indentSize * (indent - currentItemEndBracketCount + currentItemStartBracketCount),
					Side.Right,
					addSpace: false);

				Rect addBracketRect = startBracketRect.SliceOut(_buttonWidth, _spacing, Side.Left);
				if (IsRightClicked(addBracketRect))
					ShowBracketMenu(element, -1);
				else if (GUI.Button(addBracketRect, GUIContent.none))
				{
					if (isOnlyItem)
						ShowBracketMenu(element, -1);
					else
					{
						AddStartBracket(element); // No maximum
						_clearData = true;
					}
				}

				for (int i = 0; i < startLabels.Length; i++)
				{
					Rect bracketRect = startBracketRect.SliceOut(GetBracketWidth(startLabels[i]), _spacing, Side.Left);
					if (_check.StartBrackets.Contains(_startBracketIndex)) GUI.color = ErrorRed;
					if (IsHovered(bracketRect, _startBracketIndex)) GUI.color = HoveredBlue;
					if (IsRightClicked(bracketRect))
						ShowBracketMenu(element, i);
					else if (GUI.Button(bracketRect, GUIContent.none))
					{
						RemoveStartBracket(element, i);
						if (isOnlyItem) endBracketsProp.intValue = Mathf.Max(0, currentItemEndBracketCount - 1);
						_clearData = true;
					}

					GUI.Label(bracketRect, new GUIContent(startLabels[i], null, GetResult(_source.startBracketResults, _startBracketIndex++)), CenteredLabelStyle);
					GUI.color = originalColor;
				}

				Rect operationRect = isOnlyItem ? default : rect.SliceOut(_buttonWidth, _spacing, Side.Right);
				Rect endBracketRect = rect.SliceOut(endButtonCount * _indentSize, Side.Right, addSpace: false);

				if (!isLast) DrawOperator(index, operationRect, operationProp);

				// Draw end bracket buttons
				// Always show remove buttons if there are any end brackets, add button only if conditions are met
				for (int i = 0; i < endButtonCount; i++)
				{
					endBracketRect.xMin += _spacing;
					Rect bracketRect = endBracketRect.SliceOut(_buttonWidth, Side.Left, addSpace: false);
					bool isRemoveButton = i != currentItemEndBracketCount;

					if (!isRemoveButton || tooManyEndBrackets)
						GUI.color = ErrorRed;
					if (isRemoveButton && IsHovered(bracketRect, _pairs[_endBracketIndex])) GUI.color = HoveredBlue;

					if (GUI.Button(bracketRect, GUIContent.none))
					{
						endBracketsProp.intValue = !isRemoveButton
							? Mathf.Min(currentItemEndBracketCount + 1, maxEndBrackets)
							: Mathf.Max(0, currentItemEndBracketCount - 1);
						if (isOnlyItem && isRemoveButton && _pairs[_endBracketIndex] >= 0)
							RemoveStartBracket(element, _pairs[_endBracketIndex]);
						_clearData = true;
					}

					if (isRemoveButton)
						GUI.Label(bracketRect, new GUIContent(")", null, GetResult(_source.endBracketResults, _endBracketIndex++)), CenteredLabelStyle);
					GUI.color = originalColor;
				}
			}

			if (!hasProvider && typeProp.intValue == (int)ResultType.Enum)
				_check.ComparedEnums.TryAdd(index, _source.items[index].EnumType);

			bool isError = _check.Rows.Contains(index);
			if (hasProvider && !_clearData)
				SyncConversion(element);

			DrawTypeButton(rect.SliceOut(_buttonWidth, _spacing, Side.Left), index, element);

			object conversion = paramDataProp.managedReferenceValue;
			float valueWidth = Mathf.Clamp(rect.width * 0.25f, _constantMinWidth, _constantMaxWidth);
			Rect settingsRect = !hasProvider
				? rect.SliceOut(valueWidth, _spacing, Side.Right)
				: HasSettings(conversion)
					? rect.TrySliceOutInlineRect(conversion, SideX.Right, 0.25f, _spacing)
					: default;

			if (hasProvider && !isOnlyItem && _source.LastResult.IsValid)
				DrawObjectValue(rect.SliceOut(valueWidth, _spacing, Side.Right), _source.items[index]);

			if (isError) GUI.color = ErrorRed;
			EditorGUI.BeginChangeCheck();
			InterfaceObjectField_Helper.DrawObjectFieldWithDropdown(rect, providerProp, typeof(IExpressionItem), ObjectType.Any,
				FromMenu(() => Link(element, index)));
			if (EditorGUI.EndChangeCheck())
			{
				Link(element, index);
				_clearData = true;
				ApplyAndMarkDirty(_itemsProperty.serializedObject);
			}
			else if (!hasProvider)
			{
				if (!isError) GUI.color = ConstantYellow;
				if (DrawConstant(settingsRect, _source.items[index], constantProp))
				{
					_clearData = true;
					ApplyAndMarkDirty(_itemsProperty.serializedObject);
				}
			}
			else if (HasSettings(conversion))
			{
				EditorGUI.BeginChangeCheck();
				TryDrawInline(paramDataProp, settingsRect);
				if (EditorGUI.EndChangeCheck())
				{
					_clearData = true;
					ApplyAndMarkDirty(_itemsProperty.serializedObject);
				}
			}
			GUI.color = originalColor;
		}

		// Type -------------

		static readonly string[] _typeLabels = ["B", "I", "F", "E"]; // In the order of ResultType

		void DrawTypeButton(Rect rect, int index, SerializedProperty element)
		{
			ExpressionRow row = _source.items[index];
			string tooltip = row.type.ToString();
			if (row.LastResult.IsValid) tooltip += $": {row.LastResult}";
			GUIContent label = new(_typeLabels[(int)row.type], null, tooltip);
			if (!GUI.Button(rect, label, NarrowButtonStyle)) return;

			GenericMenu menu = new();
			if (row.conditionProvider != null)
			{
				Type source = row.conditionProvider.GetType();
				ResultType[] types = ExpressionConversions.GetTypes(source);
				foreach (ResultType type in _menuOrder)
				{
					if (Array.IndexOf(types, type) < 0) continue;
					menu.AddItem(new($"{_typeLabels[(int)type]}   {type}"), row.type == type, new(FromMenu(() => SetType(element, source, type))));
				}
			}
			else
			{
				_check.ComparedEnums.TryGetValue(index, out Type enumType);
				foreach (ResultType type in _menuOrder)
				{
					if (type == ResultType.Enum && enumType == null) continue;
					menu.AddItem(new($"{_typeLabels[(int)type]}   {type}"), row.type == type, new(FromMenu(() =>
					{
						element.FindPropertyRelative(nameof(ExpressionRow.type)).intValue = (int)type;
						element.FindPropertyRelative(nameof(ExpressionRow.enumType)).stringValue =
							type == ResultType.Enum ? ExpressionConversions.GetEnumName(enumType) : "";
					})));
				}
			}
			menu.DropDown(rect);
		}

		static readonly ResultType[] _menuOrder = [ResultType.Bool, ResultType.Float, ResultType.Int, ResultType.Enum];

		static void SetType(SerializedProperty element, Type source, ResultType type)
		{
			SerializedProperty data = element.FindPropertyRelative(nameof(ExpressionRow.parameterizedData));
			ExpressionConversions.TryGet(source, type, out Type conversion);
			object settings = data.managedReferenceValue?.GetType() == conversion ? data.managedReferenceValue : Create(conversion);

			element.FindPropertyRelative(nameof(ExpressionRow.type)).intValue = (int)type;
			// Kept for the constant that stays if the object is removed
			element.FindPropertyRelative(nameof(ExpressionRow.enumType)).stringValue =
				type == ResultType.Enum ? ExpressionConversions.GetEnumName(conversion.GetGenericArguments()[0]) : "";
			data.managedReferenceValue = settings;
		}

		static object Create(Type conversion) => conversion == null ? null : Activator.CreateInstance(conversion);

		/// <summary>Sets up a row after its object changed. The first type is used that fits its place, preferring those that need no conversion.</summary>
		void Link(SerializedProperty element, int index)
		{
			Object provider = element.FindPropertyRelative(nameof(ExpressionRow.conditionProvider)).objectReferenceValue;
			// An object that goes missing later must not leave a forgotten constant behind.
			element.FindPropertyRelative(nameof(ExpressionRow.constantValue)).doubleValue = 0;
			if (provider == null)
			{
				element.FindPropertyRelative(nameof(ExpressionRow.parameterizedData)).managedReferenceValue = null;
				return;
			}

			Type source = provider.GetType();
			ResultType best = default;
			int fewestErrors = int.MaxValue;
			ExpressionRow row = _source.items[index];
			(ResultType oldType, string oldEnum) = (row.type, row.enumType);
			foreach (ResultType type in ExpressionConversions.GetTypes(source))
			{
				ExpressionConversions.TryGet(source, type, out Type conversion);
				row.type = type;
				row.enumType = type == ResultType.Enum ? ExpressionConversions.GetEnumName(conversion.GetGenericArguments()[0]) : "";
				int errors = _source.Check().Rows.Count;
				if (errors >= fewestErrors) continue;
				best = type;
				fewestErrors = errors;
			}
			(row.type, row.enumType) = (oldType, oldEnum);
			SetType(element, source, best);
		}

		/// <summary>Gives a row the conversion its object and type need, if it has another one.</summary>
		static void SyncConversion(SerializedProperty element)
		{
			Type source = element.FindPropertyRelative(nameof(ExpressionRow.conditionProvider)).objectReferenceValue.GetType();
			ResultType[] types = ExpressionConversions.GetTypes(source);
			if (types.Length == 0) return;

			ResultType type = (ResultType)element.FindPropertyRelative(nameof(ExpressionRow.type)).intValue;
			if (Array.IndexOf(types, type) < 0) type = types[0];
			ExpressionConversions.TryGet(source, type, out Type conversion);
			if (type == (ResultType)element.FindPropertyRelative(nameof(ExpressionRow.type)).intValue &&
				element.FindPropertyRelative(nameof(ExpressionRow.parameterizedData)).managedReferenceValue?.GetType() == conversion) return;

			SetType(element, source, type);
			ApplyAndMarkDirty(element.serializedObject);
		}

		static bool IsUsable(Object provider) => provider == null || ExpressionConversions.GetTypes(provider.GetType()).Length > 0;

		// Constant -------------

		/// <returns>Whether the user changed it.</returns>
		static bool DrawConstant(Rect rect, ExpressionRow row, SerializedProperty constant)
		{
			double value = constant.doubleValue;
			EditorGUI.BeginChangeCheck();
			switch (row.type)
			{
				case ResultType.Bool:
					if (GUI.Button(rect, value != 0 ? "TRUE" : "FALSE")) value = value != 0 ? 0 : 1;
					break;
				case ResultType.Float:
					value = EditorGUI.FloatField(rect, (float)value);
					break;
				case ResultType.Enum when row.EnumType != null:
					value = Convert.ToInt32(EditorGUI.EnumPopup(rect, (Enum)Enum.ToObject(row.EnumType, (int)value)));
					break;
				default:
					value = EditorGUI.IntField(rect, (int)value);
					break;
			}
			if (!EditorGUI.EndChangeCheck()) return false;
			constant.doubleValue = value;
			return true;
		}

		// Operators and functions -------------

		void DrawOperator(int index, Rect rect, SerializedProperty operation)
		{
			int current = operation.intValue;
			ExpressionFunction function = GetFunctionAround(index);

			Color originalColor = GUI.color;
			if (!CanUse((Operator)current, function)) GUI.color = ErrorRed;
			if (GUI.Button(rect, new GUIContent(_operatorLabels[current], null, _operatorNames[current]), NarrowButtonStyle))
			{
				GenericMenu menu = new();
				for (int i = 0; i < _operatorLabels.Length; i++)
				{
					if (!CanUse((Operator)i, function)) continue;
					if ((Operator)i is Operator.Add or Operator.Equal or Operator.Comma or Operator.Then) menu.AddSeparator("");
					int selected = i;
					string label = _operatorLabels[i].Replace('&', '＆').Replace('/', '∕');
					menu.AddItem(new($"{label}   {_operatorNames[i]}"), i == current, new(FromMenu(() => operation.intValue = selected)));
				}
				menu.DropDown(rect);
			}
			GUI.color = originalColor;
		}

		static bool CanUse(Operator operation, ExpressionFunction function) =>
			operation != Operator.Comma || ExpressionOperations.TakesMoreValues(function);

		/// <summary>The function whose bracket the operator after the row is directly in.</summary>
		ExpressionFunction GetFunctionAround(int index)
		{
			Stack<ExpressionFunction> open = new();
			for (int i = 0; i <= index; i++)
			{
				ExpressionRow row = _source.items[i];
				for (int b = 0; b < row.startBrackets; b++) open.Push(row.GetStartFunction(b));
				for (int b = 0; b < row.endBrackets; b++) open.TryPop(out _);
			}
			return open.TryPeek(out ExpressionFunction function) ? function : ExpressionFunction.None;
		}

		static string GetBracketLabel(SerializedProperty element, int bracket)
		{
			SerializedProperty functions = GetFunctions(element);
			return GetLabel(bracket < functions.arraySize
				? (ExpressionFunction)functions.GetArrayElementAtIndex(bracket).intValue
				: ExpressionFunction.None);
		}

		static string GetLabel(ExpressionFunction function) => function == ExpressionFunction.None ? "(" : function + "(";

		/// <param name="bracket">The bracket to change, or -1 to add a new one.</param>
		void ShowBracketMenu(SerializedProperty element, int bracket)
		{
			string current = bracket < 0 ? null : GetBracketLabel(element, bracket);
			bool isOnlyItem = _itemsProperty.arraySize == 1;
			GenericMenu menu = new();
			foreach (ExpressionFunction function in EnumMetadata<ExpressionFunction>.values)
			{
				if (isOnlyItem && function == ExpressionFunction.None) continue;
				if (menu.GetItemCount() > 0 && function is ExpressionFunction.Abs or ExpressionFunction.Min or ExpressionFunction.Not) menu.AddSeparator("");
				string label = GetLabel(function);
				menu.AddItem(new(label), label == current, new(FromMenu(() =>
				{
					if (bracket < 0)
					{
						AddStartBracket(element);
						if (isOnlyItem) element.FindPropertyRelative(nameof(ExpressionRow.endBrackets)).intValue++;
					}
					MatchStartBrackets(element).GetArrayElementAtIndex(Mathf.Max(0, bracket)).intValue = (int)function;
				})));
			}
			menu.ShowAsContext();
		}

		/// <summary>Adds an opening bracket before the others.</summary>
		static void AddStartBracket(SerializedProperty element)
		{
			SerializedProperty functions = MatchStartBrackets(element);
			element.FindPropertyRelative(nameof(ExpressionRow.startBrackets)).intValue++;
			functions.InsertArrayElementAtIndex(0);
			functions.GetArrayElementAtIndex(0).intValue = (int)ExpressionFunction.None;
		}

		/// <summary>Leaves only the functions on a single row, all closed.</summary>
		static void CleanBrackets(SerializedProperty element)
		{
			SerializedProperty functions = MatchStartBrackets(element);
			for (int i = functions.arraySize - 1; i >= 0; i--)
				if (functions.GetArrayElementAtIndex(i).intValue == (int)ExpressionFunction.None) RemoveStartBracket(element, i);
			element.FindPropertyRelative(nameof(ExpressionRow.endBrackets)).intValue = functions.arraySize;
		}

		static void RemoveStartBracket(SerializedProperty element, int bracket)
		{
			MatchStartBrackets(element).DeleteArrayElementAtIndex(bracket);
			element.FindPropertyRelative(nameof(ExpressionRow.startBrackets)).intValue--;
		}

		/// <summary>Puts a Not function around the rows that were saved with a negated bool.</summary>
		void ReplaceSavedNegations()
		{
			bool hasReplaced = false;
			for (int i = 0; i < _itemsProperty.arraySize; i++)
			{
				SerializedProperty element = _itemsProperty.GetArrayElementAtIndex(i);
				SerializedProperty data = element.FindPropertyRelative(nameof(ExpressionRow.parameterizedData));
				if (data.managedReferenceValue is not ConditionParams_Bool { isNegated: true }) continue;

				// The innermost bracket, as it only negates this row
				MatchStartBrackets(element);
				element.FindPropertyRelative(nameof(ExpressionRow.startBrackets)).intValue++;
				SerializedProperty functions = MatchStartBrackets(element);
				functions.GetArrayElementAtIndex(functions.arraySize - 1).intValue = (int)ExpressionFunction.Not;
				element.FindPropertyRelative(nameof(ExpressionRow.endBrackets)).intValue++;
				data.FindPropertyRelative(nameof(ConditionParams_Bool.isNegated)).boolValue = false;
				hasReplaced = true;
			}
			if (!hasReplaced) return;

			ApplyAndMarkDirty(_itemsProperty.serializedObject);
			_source.NotifyDefinitionChanged();
		}

		static SerializedProperty GetFunctions(SerializedProperty element) =>
			element.FindPropertyRelative(nameof(ExpressionRow.startFunctions));

		/// <summary>Gives every start bracket of the row an element in the functions, and returns them.</summary>
		static SerializedProperty MatchStartBrackets(SerializedProperty element)
		{
			SerializedProperty functions = GetFunctions(element);
			int oldSize = functions.arraySize;
			functions.arraySize = element.FindPropertyRelative(nameof(ExpressionRow.startBrackets)).intValue;
			for (int i = oldSize; i < functions.arraySize; i++) // Unity fills it with copies of the last one
				functions.GetArrayElementAtIndex(i).intValue = (int)ExpressionFunction.None;
			return functions;
		}

		// Results -------------

		/// <summary>The object's own value, or the result of the row if it has none.</summary>
		static void DrawObjectValue(Rect rect, ExpressionRow row)
		{
			Color originalColor = GUI.color;
			GUI.color = EvaluatedGreen;
			string value = (row.LastObjectValue.IsValid ? row.LastObjectValue : row.LastResult).ToString();
			GUI.Label(rect, new GUIContent(value, null, value), EditorStyles.textField); // A real field would take the focus from the ones after it
			GUI.color = originalColor;
		}

		/// <summary>The tooltip of a bracket.</summary>
		static string GetResult(List<ExpressionValue> results, int bracket) => bracket < results.Count ? results[bracket].ToString() : "";

		void FindPairs()
		{
			_pairs.Clear();
			Stack<int> open = new();
			int startIndex = 0;
			foreach (ExpressionRow row in _source.items)
			{
				for (int b = 0; b < row.startBrackets; b++) open.Push(startIndex++);
				for (int b = 0; b < row.endBrackets; b++) _pairs.Add(open.TryPop(out int start) ? start : -1);
			}
		}

		void UpdateHoveredBracket()
		{
			if (_pairs.Count == 0 && _hoveredBracket < 0) return;
			EditorWindow window = _currentView?.GetValue(null) is { } view ? _actualView?.GetValue(view) as EditorWindow : null;
			if (window != null) window.wantsMouseMove = true;

			int hovered = _hoveredPath == _sourceProperty.propertyPath ? _hoveredBracket : -1;
			if (_mouseOverBracket != hovered)
			{
				_hoveredBracket = _mouseOverBracket;
				_hoveredPath = _sourceProperty.propertyPath;
				HandleUtility.Repaint();
			}

			// Nothing tells when the mouse leaves the rows, so look again
			if (_mouseOverBracket < 0 || _isRepaintPlanned || window == null) return;
			_isRepaintPlanned = true;
			window.rootVisualElement.schedule.Execute(() =>
			{
				_isRepaintPlanned = false;
				window.Repaint();
			}).StartingIn(100);
		}

		/// <summary>Whether the mouse is over the bracket or its pair.</summary>
		bool IsHovered(Rect rect, int startBracket)
		{
			if (rect.Contains(Event.current.mousePosition)) _mouseOverBracket = startBracket;
			return startBracket >= 0 && startBracket == _hoveredBracket && _hoveredPath == _sourceProperty.propertyPath;
		}

		static float GetBracketWidth(string label) =>
			label.Length == 1 ? _buttonWidth : CenteredLabelStyle.CalcSize(new(label)).x + 4;

		bool IsRightClicked(Rect rect)
		{
			Event e = Event.current;
			if (e.type != EventType.MouseDown || e.button != 1 || !rect.Contains(e.mousePosition)) return false;
			e.Use();
			return true;
		}

		/// <summary>The only field of ConditionParams_Bool is for old rows.</summary>
		static bool HasSettings(object conversion) => conversion is IExpressionParams ||
			conversion is not (null or ConditionParams_Bool) && conversion.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance).Length > 0;

		static void TryDrawInline(SerializedProperty property, Rect rect)
		{
			object managedObj = property.managedReferenceValue;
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
			float fieldWidth = (rect.width - (allFields.Length - 1) * _spacing) / allFields.Length;
			foreach (FieldInfo field in allFields)
			{
				SerializedProperty prop = property.FindPropertyRelative(field.Name);
				EditorGUI.PropertyField(rect.SliceOut(fieldWidth, _spacing, Side.Left), prop, GUIContent.none);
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

		public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
		{
			_source = (ExpressionSource)property.GetObjectOfProperty();
			_itemsProperty = property.FindPropertyRelative(nameof(ExpressionSource.items));
			EnsureAtLeastOneItem();
			if (_itemsProperty.arraySize <= 1) return _singleLineHeight;
			if (!property.isExpanded) return _singleLineHeight;
			EnsureItemsList();
			return _singleLineHeight + (_itemsList?.GetHeight() ?? 0);
		}

		void DrawEvaluateButton(Rect rect, bool thin)
		{
			Color originalColor = GUI.color;

			if (!thin) rect.height -= 1;
			ExpressionValue result = _source.LastResult;
			GUIContent content = !thin
				? GetStatus()
				: !result.IsValid
					? new("▶︎", null, "Click to evaluate.")
					: new(_source.FormatValue(), null, $"{_source.FormatValue()}\nClick to remove the result.");
			if (_check.Rows.Count == 0)
				GUI.color = result.IsValid ? EvaluatedGreen : originalColor;
			else if (!thin)
				GUI.color = ErrorRed;

			if (GUI.Button(rect, content, thin ? EditorStyles.miniButton : SmallButtonsStyle))
			{
				if (result.IsValid)
					_source.ClearEvaluationData();
				else
					_source.EvaluateForInspector();

				_itemsProperty.serializedObject.ApplyModifiedProperties();
			}

			// Restore color
			GUI.color = originalColor;
		}

		/// <summary>The same for every type of source.</summary>
		GUIContent GetStatus()
		{
			ResultType type = _source.ValueType;
			if (_check.HasWrongResultType) return new($"✖ {type} Incorrect Result Type", null, $"The result of the expression can't be used as {type}.");
			if (_check.Rows.Count > 0) return new($"✖ {type} Incorrect Expression", null, "The types of the red rows don't fit.");
			return _source.LastResult.IsValid
				? new($"✔ {type} Evaluated: {_source.FormatValue()}", null, "Click to remove the result.")
				: new($"▶︎ {type} Not Evaluated", null, "Click to evaluate.");
		}

		void EnsureAtLeastOneItem()
		{
			if (_itemsProperty.arraySize > 0) return;
			AddItem(_itemsProperty);
			_itemsProperty.serializedObject.ApplyModifiedProperties();
		}
	}
}
#endif
