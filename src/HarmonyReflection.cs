using System.Reflection;
using HarmonyLib;

namespace BBCR.GeneticsPlus
{
    internal static class HarmonyReflection
    {
        public static T GetField<T>(object instance, string fieldName)
        {
            if (instance == null) return default(T);
            FieldInfo fi = AccessTools.Field(instance.GetType(), fieldName);
            if (fi == null)
            {
                if (GeneticsPlusPlugin.Log != null)
                    GeneticsPlusPlugin.Log.LogWarning("Field '" + fieldName + "' not found on " + instance.GetType().Name + ".");
                return default(T);
            }
            return (T)fi.GetValue(instance);
        }
    }
}
