#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using UnityEngine.Assemblies;
using Object = UnityEngine.Object;

namespace SeriaLogic.Editor
{
	[NoAutoStaticsCleanup]
	internal sealed class InterfaceObjectDropdown : AdvancedDropdown
	{
		static readonly Dictionary<Type, List<Type>> _componentTypesCache = new();
		static readonly Dictionary<Type, List<Type>> _scriptableTypesCache = new();

		static Texture2D _monoBehaviourIcon;
		static Texture2D _scriptableObjectIcon;

		static Texture2D MonoBehaviourIcon => _monoBehaviourIcon = _monoBehaviourIcon != null ? _monoBehaviourIcon : EditorGUIUtility.IconContent("cs Script Icon").image as Texture2D;
		static Texture2D ScriptableObjectIcon => _scriptableObjectIcon = _scriptableObjectIcon != null ? _scriptableObjectIcon : EditorGUIUtility.IconContent("ScriptableObject Icon").image as Texture2D;

		readonly Type _interfaceType;
		readonly ObjectType _objectType;
		readonly SerializedProperty _targetProperty;

		public InterfaceObjectDropdown(AdvancedDropdownState state, SerializedProperty targetProperty, Type interfaceType, ObjectType objectType) : base(state)
		{
			_interfaceType = interfaceType;
			_objectType = objectType;
			_targetProperty = targetProperty;
			minimumSize = new(260, 320);
		}

		protected override AdvancedDropdownItem BuildRoot()
		{
			AdvancedDropdownItem root = new($"Select {_interfaceType.NiceTypeName()}");

			// Get all candidates based on objectType filter
			List<Object> allCandidates = new();

			if (_objectType is ObjectType.MonoBehaviour or ObjectType.Any)
				allCandidates.AddRange(GetComponentCandidates(_interfaceType));

			if (_objectType is ObjectType.ScriptableObject or ObjectType.Any)
				allCandidates.AddRange(GetScriptableObjectCandidates(_interfaceType));

			if (allCandidates.Count == 0)
			{
				root.AddChild(new AdvancedDropdownItem("<No matching objects>") { enabled = false });
				return root;
			}

			// Group by concrete type
			IOrderedEnumerable<IGrouping<Type, Object>> groupedByType = allCandidates
				.GroupBy(obj => obj.GetType())
				.OrderBy(g => g.Key.Name);

			foreach (IGrouping<Type, Object> typeGroup in groupedByType)
			{
				Type concreteType = typeGroup.Key;
				string groupName = concreteType.NiceTypeName();

				Texture2D categoryIcon = typeof(MonoBehaviour).IsAssignableFrom(concreteType) ? MonoBehaviourIcon : ScriptableObjectIcon;
				AdvancedDropdownItem typeGroupItem = new(groupName) { icon = categoryIcon };

				foreach (Object obj in typeGroup.OrderBy(o => o.name))
				{
					string itemName = obj is Component component
						? component.gameObject.name
						: obj.name;
					Texture2D icon = EditorGUIUtility.ObjectContent(obj, concreteType).image as Texture2D;
					typeGroupItem.AddChild(new InterfaceDropdownItem(itemName, obj, icon));
				}

				root.AddChild(typeGroupItem);
			}

			return root;
		}

		protected override void ItemSelected(AdvancedDropdownItem item)
		{
			if (item is not InterfaceDropdownItem typedItem || _targetProperty == null)
				return;

			SerializedObject so = _targetProperty.serializedObject;
			SerializedProperty property = so.FindProperty(_targetProperty.propertyPath);
			if (property == null)
				return;

			property.objectReferenceValue = typedItem.Target;
			so.ApplyModifiedProperties();
		}

		static IEnumerable<Object> GetComponentCandidates(Type interfaceType)
		{
			if (interfaceType == null)
				yield break;

			foreach (Type type in GetImplementingTypes(interfaceType, typeof(Component)))
			{
				foreach (Object obj in
						 Object.FindObjectsByType(type, FindObjectsInactive.Include))
					yield return obj;

				foreach (string guid in AssetDatabase.FindAssets($"t:{type.Name}"))
				{
					string path = AssetDatabase.GUIDToAssetPath(guid);
					GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
					if (prefab == null)
						continue;
					Component component = prefab.GetComponent(type);
					if (component != null)
						yield return component;
				}
			}
		}

		static IEnumerable<Object> GetScriptableObjectCandidates(Type interfaceType)
		{
			if (interfaceType == null)
				yield break;

			foreach (Type type in GetImplementingTypes(interfaceType, typeof(ScriptableObject)))
				foreach (string guid in AssetDatabase.FindAssets($"t:{type.Name}"))
				{
					string path = AssetDatabase.GUIDToAssetPath(guid);
					Object asset = AssetDatabase.LoadAssetAtPath(path, type);
					if (asset != null)
						yield return asset;
				}
		}

		static List<Type> GetImplementingTypes(Type interfaceType, Type baseType)
		{
			Dictionary<Type, List<Type>> cache = baseType == typeof(Component)
				? _componentTypesCache
				: _scriptableTypesCache;
			if (cache.TryGetValue(interfaceType, out List<Type> cached))
				return cached;

			// Unity's TypeCache: Assembly.GetTypes() throws for an assembly whose references can't load (e.g. Mono.Cecil).
			List<Type> types;

			// Support for generic interface definitions (e.g., IParameterizedCondition<>)
			if (interfaceType.IsGenericTypeDefinition)
			{
				types = TypeCache.GetTypesDerivedFrom(baseType)
					.Where(type => !type.IsAbstract && !type.IsInterface)
					.Where(type => type.GetInterfaces().Any(i =>
						i.IsGenericType && i.GetGenericTypeDefinition() == interfaceType))
					.ToList();
			}
			else
			{
				types = TypeCache.GetTypesDerivedFrom(baseType)
					.Where(type => !type.IsAbstract && !type.IsInterface)
					.Where(type => InterfaceObjectField_Helper.Fits(interfaceType, type))
					.ToList();
			}

			cache[interfaceType] = types;
			return types;
		}
	}

	internal sealed class InterfaceDropdownItem : AdvancedDropdownItem
	{
		public Object Target { get; }

		public InterfaceDropdownItem(string name, Object target, Texture2D icon) : base(name)
		{
			Target = target;
			this.icon = icon;
		}
	}
}

#endif
