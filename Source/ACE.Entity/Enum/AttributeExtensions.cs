using System.Diagnostics.CodeAnalysis;

namespace ACE.Entity.Enum
{
    public static class AttributeExtensions
    {
        [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Trimming never removes the literal fields of an enum.")]
        public static T GetAttributeOfType<T>(this System.Enum enumVal) where T : System.Attribute
        {
            var type = enumVal.GetType();
            var memInfo = type.GetMember(enumVal.ToString());
            var attributes = memInfo[0].GetCustomAttributes(typeof(T), false);
            return (attributes.Length > 0) ? (T)attributes[0] : null;
        }
    }
}
