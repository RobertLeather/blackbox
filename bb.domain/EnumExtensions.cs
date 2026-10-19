namespace bb.domain;

using System.ComponentModel;
using System.Reflection;

public static class EnumExtensions
{
    // Extension method to get the Description attribute value
    public static string GetDescription(this Enum value)
    {
        FieldInfo? field = value.GetType().GetField(value.ToString());
        DescriptionAttribute? attribute = field == null
            ? null
            : (DescriptionAttribute?)Attribute.GetCustomAttribute(field, typeof(DescriptionAttribute));

        return attribute?.Description ?? value.ToString();
    }
}