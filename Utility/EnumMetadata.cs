using System;
using Unity.Scripting.LifecycleManagement;

namespace SeriaLogic
{
	[NoAutoStaticsCleanup]
	static class EnumMetadata<TEnum> where TEnum : Enum
	{
		public static readonly string[] names = Enum.GetNames(typeof(TEnum));
		public static readonly TEnum[] values = GetValues();

		static TEnum[] GetValues()
		{
			Array array = Enum.GetValues(typeof(TEnum));
			TEnum[] typedValues = new TEnum[array.Length];
			array.CopyTo(typedValues, 0);
			return typedValues;
		}
	}
}
