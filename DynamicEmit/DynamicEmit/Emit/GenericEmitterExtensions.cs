using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace DynamicEmit;

public static class GenericEmitterExtensions
{
    public static Dictionary<string, GenericTypeParameterBuilder> ApplyGenericParameters(
        this TypeDescriptor descriptor,
        TypeBuilder typeBuilder)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(typeBuilder);

        return ApplyCore(
            descriptor.GenericParameters,
            names => typeBuilder.DefineGenericParameters(names));
    }

    public static Dictionary<string, GenericTypeParameterBuilder> ApplyGenericParameters(
        this MethodDescriptor descriptor,
        MethodBuilder methodBuilder)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(methodBuilder);

        return ApplyCore(
            descriptor.GenericParameters,
            names => methodBuilder.DefineGenericParameters(names));
    }

    private static Dictionary<string, GenericTypeParameterBuilder> ApplyCore(
        IEnumerable<GenericParameterDescriptor> descriptors,
        Func<string[], GenericTypeParameterBuilder[]> defineFunc)
    {
        var list = descriptors.ToList();
        var map = new Dictionary<string, GenericTypeParameterBuilder>();
        if (list.Count == 0) return map;

        var names = list.Select(g => g.Name).ToArray();
        var builders = defineFunc(names);

        for (var i = 0; i < list.Count; i++)
        {
            var desc = list[i];
            var builder = builders[i];

            if (desc.Attributes != GenericParameterAttributes.None)
                builder.SetGenericParameterAttributes(desc.Attributes);

            if (desc.BaseTypeConstraint is not null)
                builder.SetBaseTypeConstraint(desc.BaseTypeConstraint);

            if (desc.InterfaceConstraints.Count > 0)
                builder.SetInterfaceConstraints(desc.InterfaceConstraints.ToArray());

            map[desc.Name] = builder;
        }

        return map;
    }
}