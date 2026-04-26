namespace DevexpressXAFBlazorOtp.Blazor.Server.Controllers;

internal static class GlassCssClassHelper {
    public static void AppendCssClass(object target, string propertyName, string className) {
        if(target is null || string.IsNullOrWhiteSpace(className)) {
            return;
        }

        var property = target.GetType().GetProperty(propertyName);
        if(property?.CanRead != true || property.CanWrite != true || property.PropertyType != typeof(string)) {
            return;
        }

        var current = property.GetValue(target) as string ?? string.Empty;
        if(current.Contains(className, StringComparison.Ordinal)) {
            return;
        }

        property.SetValue(target, string.IsNullOrWhiteSpace(current) ? className : $"{current} {className}");
    }

    public static object GetPropertyValue(object target, params string[] propertyNames) {
        if(target is null) {
            return null;
        }

        foreach(var propertyName in propertyNames) {
            var property = target.GetType().GetProperty(propertyName);
            var value = property?.GetValue(target);
            if(value is not null) {
                return value;
            }
        }

        return null;
    }
}
