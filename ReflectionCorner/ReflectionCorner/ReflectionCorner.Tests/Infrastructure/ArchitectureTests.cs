using System.Reflection;
using ReflectionCorner.Infrastructure.Data;

namespace ReflectionCorner.Tests.Infrastructure;

/// <summary>
/// Guards the ARCHITECTURE.md rule: Infrastructure must not depend on Modules/*,
/// except the entity types (<c>*.Models</c>) that ApplicationDbContext maps.
/// </summary>
public class ArchitectureTests
{
    private const BindingFlags AllMembers =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    [Fact]
    public void Infrastructure_DoesNotDependOnModuleServicesOrPages()
    {
        var assembly = typeof(ApplicationDbContext).Assembly;
        var infrastructureTypes = assembly.GetTypes()
            .Where(t => t.Namespace?.StartsWith("ReflectionCorner.Infrastructure", StringComparison.Ordinal) == true);

        var violations = new List<string>();
        foreach (var type in infrastructureTypes)
        {
            foreach (var used in ReferencedTypes(type))
            {
                var ns = used.Namespace ?? "";
                if (ns.StartsWith("ReflectionCorner.Modules", StringComparison.Ordinal) && !ns.EndsWith(".Models", StringComparison.Ordinal))
                    violations.Add($"{type.FullName} -> {used.FullName}");
            }
        }

        Assert.True(violations.Count == 0, "Infrastructure depends on module internals:\n" + string.Join("\n", violations.Distinct()));
    }

    private static IEnumerable<Type> ReferencedTypes(Type type)
    {
        foreach (var field in type.GetFields(AllMembers))
            foreach (var t in Expand(field.FieldType)) yield return t;

        foreach (var property in type.GetProperties(AllMembers))
            foreach (var t in Expand(property.PropertyType)) yield return t;

        foreach (var method in type.GetMethods(AllMembers).Cast<MethodBase>().Concat(type.GetConstructors(AllMembers)))
        {
            foreach (var parameter in method.GetParameters())
                foreach (var t in Expand(parameter.ParameterType)) yield return t;

            if (method is MethodInfo info)
                foreach (var t in Expand(info.ReturnType)) yield return t;
        }
    }

    private static IEnumerable<Type> Expand(Type type)
    {
        if (type.IsArray || type.IsByRef || type.IsPointer)
            type = type.GetElementType()!;

        yield return type;
        if (type.IsGenericType)
            foreach (var argument in type.GetGenericArguments())
                foreach (var t in Expand(argument)) yield return t;
    }
}
