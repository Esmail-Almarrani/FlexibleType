

using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using DynamicEmit.Core;
using DynamicEmit.Fluent;
using Xunit;

namespace DynamicEmit.Tests;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class MetadataTagAttribute : Attribute
{
    public MetadataTagAttribute(string tag)
    {
        Tag = tag;
    }

    public string Tag { get; }
    public int Priority { get; set; }
    public string? Category;
}

public sealed class GenericsAndAttributesTests
{
    [Fact]
    public void EmitGenericClass_WithConstraints_AppliesGenericParametersAndConstraints()
    {
        var descriptor = DynamicTypeBuilder.Create("Repository")
            .InNamespace("DynamicEmit.Tests.Generics")
            .AsClass()
            .BuildDescriptor()
            .AddGenericParameter(
                name: "TEntity",
                attributes: GenericParameterAttributes.ReferenceTypeConstraint | GenericParameterAttributes.DefaultConstructorConstraint,
                baseTypeConstraint: null,
                interfaceConstraints: [typeof(IDisposable)]);

        using var emitter = new CollectibleDynamicEmitter("Test.GenericClassAsm");
        var openGenericType = emitter.EmitOrGet(descriptor, "Repository_TEntity_v1");

        Assert.True(openGenericType.IsGenericTypeDefinition);

        var genericArgs = openGenericType.GetGenericArguments();
        Assert.Single(genericArgs);

        var tEntity = genericArgs[0];
        Assert.Equal("TEntity", tEntity.Name);
        Assert.True(tEntity.GenericParameterAttributes.HasFlag(GenericParameterAttributes.ReferenceTypeConstraint));
        Assert.True(tEntity.GenericParameterAttributes.HasFlag(GenericParameterAttributes.DefaultConstructorConstraint));
        Assert.Contains(typeof(IDisposable), tEntity.GetGenericParameterConstraints());
    }

    [Fact]
    public void EmitGenericClass_ClosedWithTypeArgument_CanBeInstantiated()
    {
        var descriptor = DynamicTypeBuilder.Create("Holder")
            .InNamespace("DynamicEmit.Tests.Generics")
            .AsClass()
            .WithProperty<int>("Code")
            .BuildDescriptor()
            .AddGenericParameter("TValue");

        using var emitter = new CollectibleDynamicEmitter("Test.ClosedGenericAsm");
        var openType = emitter.EmitOrGet(descriptor, "Holder_v1");
        var closedType = openType.MakeGenericType(typeof(string));

        Assert.False(closedType.IsGenericTypeDefinition);
        Assert.True(closedType.IsConstructedGenericType);

        var instance = Activator.CreateInstance(closedType);
        Assert.NotNull(instance);
    }

    [Fact]
    public void EmitTypeAndMethod_WithCustomAttributeAndNamedMembers_AppliesAttributeMetadata()
    {
        var typeAttr = new AttributeDescriptor
        {
            AttributeType = typeof(MetadataTagAttribute),
            ConstructorArguments = ["ServiceType"],
            NamedProperties = { ["Priority"] = 10 },
            NamedFields = { ["Category"] = "Core" }
        };

        var methodAttr = new AttributeDescriptor
        {
            AttributeType = typeof(MetadataTagAttribute),
            ConstructorArguments = ["ExecuteAction"],
            NamedProperties = { ["Priority"] = 5 }
        };

        var methodDesc = new MethodDescriptor
        {
            Name = "Run",
            ReturnType = typeof(void),
            EmitBody = il => il.Emit(OpCodes.Ret)
        };
        methodDesc.AttributesList.Add(methodAttr);

        var typeDesc = DynamicTypeBuilder.Create("WorkerService")
            .InNamespace("DynamicEmit.Tests.Attributes")
            .AsClass()
            .BuildDescriptor();
        typeDesc.AttributesList.Add(typeAttr);
        typeDesc.Methods.Add(methodDesc);

        using var emitter = new CollectibleDynamicEmitter("Test.AttributesAsm");
        var emittedType = emitter.EmitOrGet(typeDesc, "WorkerService_Attr_v1");

        var classAttr = emittedType.GetCustomAttribute<MetadataTagAttribute>();
        Assert.NotNull(classAttr);
        Assert.Equal("ServiceType", classAttr.Tag);
        Assert.Equal(10, classAttr.Priority);
        Assert.Equal("Core", classAttr.Category);

        var runMethod = emittedType.GetMethod("Run");
        Assert.NotNull(runMethod);

        var runAttr = runMethod.GetCustomAttribute<MetadataTagAttribute>();
        Assert.NotNull(runAttr);
        Assert.Equal("ExecuteAction", runAttr.Tag);
        Assert.Equal(5, runAttr.Priority);
    }
}