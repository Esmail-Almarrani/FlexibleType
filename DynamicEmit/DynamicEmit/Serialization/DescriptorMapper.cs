using System.Reflection.Emit;

namespace DynamicEmit.Serialization;
public static class DescriptorMapper
{
    public static TypeDescriptor ToRuntimeDescriptor(
        this SerializableTypeDescriptor source,
        IlBodyRegistry? bodyRegistry = null)
    {
        ArgumentNullException.ThrowIfNull(source);

        var fullName = string.IsNullOrWhiteSpace(source.Namespace)
            ? source.Name
            : $"{source.Namespace}.{source.Name}";

        var kind = source.Kind switch
        {
            SerializableDynamicKind.Enum => DynamicKind.Enum,
            SerializableDynamicKind.Struct => DynamicKind.Struct,
            _ => DynamicKind.Class
        };

        var target = new TypeDescriptor
        {
            Name = fullName,
            Namespace = source.Namespace,
            Kind = kind,
            Attributes = source.Attributes,
            BaseType = ResolveRequiredType(source.BaseTypeAssemblyQualifiedName),
            EnumUnderlyingType = ResolveRequiredType(source.EnumUnderlyingTypeAssemblyQualifiedName),
            IsFlagsEnum = source.IsFlagsEnum
        };

        foreach (var ifaceName in source.InterfaceAssemblyQualifiedNames)
            target.Interfaces.Add(ResolveRequiredType(ifaceName));

        foreach (var prop in source.Properties)
        {
            target.Properties.Add(new PropertyDescriptor
            {
                Name = prop.Name,
                PropertyType = ResolveRequiredType(prop.PropertyTypeAssemblyQualifiedName),
                CanRead = prop.CanRead,
                CanWrite = prop.CanWrite,
                IsVirtual = prop.IsVirtual
            });
        }

        foreach (var member in source.EnumMembers)
        {
            target.EnumMembers.Add(new EnumMemberDescriptor
            {
                Name = member.Name,
                Value = member.RawValue
            });
        }

        foreach (var method in source.Methods)
        {
            Action<ILGenerator>? emitBody = null;
            if (!string.IsNullOrWhiteSpace(method.BodyHandlerKey))
            {
                if (bodyRegistry is null || !bodyRegistry.TryGet(method.BodyHandlerKey, out emitBody))
                {
                    throw new KeyNotFoundException($"No IL body handler registered for key '{method.BodyHandlerKey}'.");
                }
            }

            var methodDesc = new MethodDescriptor
            {
                Name = method.Name,
                ReturnType = ResolveRequiredType(method.ReturnTypeAssemblyQualifiedName),
                ParameterTypes = method.ParameterTypeAssemblyQualifiedNames
                    .Select(ResolveRequiredType)
                    .ToArray(),
                Attributes = method.Attributes,
                EmitBody = emitBody
            };

            foreach (var gp in method.GenericParameters)
            {
                methodDesc.AddGenericParameter(
                    gp.Name,
                    gp.Attributes,
                    gp.BaseTypeConstraintAssemblyQualifiedName is { } baseName
                        ? ResolveRequiredType(baseName)
                        : null,
                    gp.InterfaceConstraintAssemblyQualifiedNames.Select(ResolveRequiredType).ToArray());
            }

            target.Methods.Add(methodDesc);
        }

        foreach (var gp in source.GenericParameters)
        {
            target.AddGenericParameter(
                gp.Name,
                gp.Attributes,
                gp.BaseTypeConstraintAssemblyQualifiedName is { } baseName
                    ? ResolveRequiredType(baseName)
                    : null,
                gp.InterfaceConstraintAssemblyQualifiedNames.Select(ResolveRequiredType).ToArray());
        }

        return target;
    }

    private static Type ResolveRequiredType(string assemblyQualifiedName)
    {
        return Type.GetType(assemblyQualifiedName, throwOnError: true)!;
    }
}