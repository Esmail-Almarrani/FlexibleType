using System;
using System.Collections.Generic;
using System.Reflection;

namespace DynamicEmit;

public sealed class GenericParameterDescriptor
{
    public required string Name { get; init; }
    public GenericParameterAttributes Attributes { get; init; } = GenericParameterAttributes.None;
    public Type? BaseTypeConstraint { get; init; }
    public List<Type> InterfaceConstraints { get; } = [];
}