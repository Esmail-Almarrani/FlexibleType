using System.Reflection;

namespace DynamicEmit;

public static class GenericDescriptorExtensions
{
    public static TypeDescriptor AddGenericParameter(
        this TypeDescriptor descriptor,
        string name,
        GenericParameterAttributes attributes = GenericParameterAttributes.None,
        Type? baseTypeConstraint = null,
        params Type[] interfaceConstraints)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        var gp = new GenericParameterDescriptor
        {
            Name = name,
            Attributes = attributes,
            BaseTypeConstraint = baseTypeConstraint
        };
        gp.InterfaceConstraints.AddRange(interfaceConstraints);
        descriptor.GenericParameters.Add(gp);
        return descriptor;
    }

    public static MethodDescriptor AddGenericParameter(
        this MethodDescriptor descriptor,
        string name,
        GenericParameterAttributes attributes = GenericParameterAttributes.None,
        Type? baseTypeConstraint = null,
        params Type[] interfaceConstraints)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        var gp = new GenericParameterDescriptor
        {
            Name = name,
            Attributes = attributes,
            BaseTypeConstraint = baseTypeConstraint
        };
        gp.InterfaceConstraints.AddRange(interfaceConstraints);
        descriptor.GenericParameters.Add(gp);
        return descriptor;
    }
}
