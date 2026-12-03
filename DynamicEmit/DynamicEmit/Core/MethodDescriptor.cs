using System.Reflection;
using System.Reflection.Emit;

namespace DynamicEmit;

public sealed class MethodDescriptor
{
    public required string Name { get; init; }
    public required Type ReturnType { get; init; }
    public Type[] ParameterTypes { get; init; } = Type.EmptyTypes;
    public MethodAttributes Attributes { get; init; } = MethodAttributes.Public | MethodAttributes.HideBySig;
    public Action<ILGenerator>? EmitBody { get; init; }
    public List<AttributeDescriptor> AttributesList { get; } = [];
    public List<GenericParameterDescriptor> GenericParameters { get; } = [];

    //// في MethodDescriptor:
    //public Func<IReadOnlyDictionary<string, GenericTypeParameterBuilder>, Type>? ResolveReturnType { get; init; }
    //public Action<ILGenerator, IReadOnlyDictionary<string, GenericTypeParameterBuilder>>? EmitBodyWithGenerics { get; init; }
}
