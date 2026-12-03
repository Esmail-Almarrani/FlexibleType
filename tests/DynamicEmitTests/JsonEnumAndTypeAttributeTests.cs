using DynamicEmit.Core;
using DynamicEmit.Fluent;
using DynamicEmit.Serialization;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using Xunit;

namespace DynamicEmit.Tests;

public enum HandlerScope
{
    Internal = 0,
    External = 1,
    Admin = 2
}

public sealed class DummyPayload
{
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public sealed class HandlerMetadataAttribute : Attribute
{
    public HandlerMetadataAttribute(string name)
    {
        Name = name;
    }

    public string Name { get; }
    public HandlerScope Scope { get; set; }
    public Type? PayloadType { get; set; }
}

public sealed class JsonEnumAndTypeAttributeTests
{
    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        Converters = { new TypeJsonConverter() }
    };
    [Fact]
    public void EmitType_WithEnumAndTypeAttributePropertiesFromJson_RestoresBothValues()
    {
        var originalAttr = new AttributeDescriptor
        {
            AttributeType = typeof(HandlerMetadataAttribute),
            ConstructorArguments = ["OrderCreatedHandler"],
            NamedProperties = new Dictionary<string, object?>
            {
                ["Scope"] = nameof(HandlerScope.External),
                ["PayloadType"] = typeof(DummyPayload).AssemblyQualifiedName
            }
        };

        var json = JsonSerializer.Serialize(originalAttr, _options);
        var deserializedAttr = JsonSerializer.Deserialize<AttributeDescriptor>(json, _options)!;

        Assert.IsType<JsonElement>(deserializedAttr.NamedProperties["Scope"]);
        Assert.IsType<JsonElement>(deserializedAttr.NamedProperties["PayloadType"]);

        var typeDesc = DynamicTypeBuilder.Create("OrderCreatedConsumer")
            .InNamespace("DynamicEmit.Tests.JsonAttributes")
            .AsClass()
            .BuildDescriptor();
        typeDesc.AttributesList.Add(deserializedAttr);

        using var emitter = new CollectibleDynamicEmitter("Test.JsonEnumTypeAttrAsm");
        var emittedType = emitter.EmitOrGet(typeDesc, "OrderCreatedConsumer_v1");

        var appliedAttr = emittedType.GetCustomAttribute<HandlerMetadataAttribute>();
        Assert.NotNull(appliedAttr);
        Assert.Equal("OrderCreatedHandler", appliedAttr.Name);
        Assert.Equal(HandlerScope.External, appliedAttr.Scope);
        Assert.Equal(typeof(DummyPayload), appliedAttr.PayloadType);
    }
}