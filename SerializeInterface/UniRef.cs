using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SeriaLogic
{
	public enum ObjectType { MonoBehaviour, ScriptableObject, Any }

	public static class UnityObjectWithInterfaceHelper
	{
		public static string FieldName_UnderlyingValue => "underlyingValue";
		public static bool IsNull<T>(this UnityObjectWithInterfaceBase<T> obj) where T : class
			=> obj == null || obj.UnderlyingUnityObject == null;
		public static bool HasValue<T>(this UnityObjectWithInterfaceBase<T> obj) where T : class
			=> obj != null && obj.UnderlyingUnityObject != null;
	}

	[Serializable]
	public abstract class UnityObjectWithInterfaceBase
	{
		public abstract ObjectType UnityObjectType { get; }
	}

	[Serializable]
	public abstract class UnityObjectWithInterfaceBase<TInterface> : UnityObjectWithInterfaceBase
		where TInterface : class
	{
		[SerializeField] Object underlyingValue;

		public TInterface Interface
		{
			get => underlyingValue switch
			{
				TInterface @interface => @interface,
				_ => null
			};

			set => underlyingValue = value switch
			{
				Object newValue => newValue,
				_ => null
			};
		}

		public Object UnderlyingUnityObject
		{
			get => underlyingValue;
			set => underlyingValue = value;
		}

		protected UnityObjectWithInterfaceBase() { }

		protected UnityObjectWithInterfaceBase(Object target) => underlyingValue = target;

		protected UnityObjectWithInterfaceBase(TInterface @interface) => underlyingValue = @interface as Object;

		public static implicit operator TInterface(UnityObjectWithInterfaceBase<TInterface> obj) => obj.Interface;
	}

	/// <summary>
	/// Unity Object with Interface of TInterface type.
	/// </summary>
	[Serializable]
	public class UniRef<TInterface> : UnityObjectWithInterfaceBase<TInterface> where TInterface : class
	{
		public sealed override ObjectType UnityObjectType => ObjectType.Any;
		public UniRef(Object target) : base(target) { }
		public UniRef(TInterface @interface) : base(@interface) { }
	}

	/// <summary>
	/// MonoBehaviour Object with Interface of TInterface type.
	/// </summary>
	[Serializable]
	public class MbRef<TInterface> : UnityObjectWithInterfaceBase<TInterface> where TInterface : class
	{
		public sealed override ObjectType UnityObjectType => ObjectType.MonoBehaviour;
		public MbRef(Object target) : base(target) { }
		public MbRef(TInterface @interface) : base(@interface) { }
	}
	
	/// <summary>
	/// ScriptableObject Object with Interface of TInterface type.
	/// </summary>
	[Serializable]
	public class SoRef<TInterface> : UnityObjectWithInterfaceBase<TInterface> where TInterface : class
	{
		public sealed override ObjectType UnityObjectType => ObjectType.ScriptableObject;
		public SoRef(Object target) : base(target) { }
		public SoRef(TInterface @interface) : base(@interface) { }
	}

	
}