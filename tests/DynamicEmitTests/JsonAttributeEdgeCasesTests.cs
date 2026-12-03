using System;
using System.Collections.Generic;
using System.Text.Json;
using DynamicEmit.Core;
using DynamicEmit.Fluent;
using DynamicEmit.Serialization;
using Xunit;

namespace DynamicEmit.Tests;

public sealed class JsonAttributeEdgeCasesTests
{
    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        Converters = { new TypeJsonConverter() }
    };

    [Fact]
    public void EmitType_WithInvalidTypeNameInJson_ThrowsException()
    {
        var attrDesc = new AttributeDescriptor
        {
            AttributeType = typeof(HandlerMetadataAttribute),
            ConstructorArguments = ["InvalidTypeHandler"],
            NamedProperties = new Dictionary<string, object?>
            {
                ["PayloadType"] = "NonExistent.Namespace.FakeType, NonExistentAssembly"
            }
        };

        var json = JsonSerializer.Serialize(attrDesc, _options);
        var deserialized = JsonSerializer.Deserialize<AttributeDescriptor>(json, _options)!;

        var typeDesc = DynamicTypeBuilder.Create("BrokenTypeConsumer")
            .InNamespace("DynamicEmit.Tests.JsonAttributes")
            .AsClass()
            .BuildDescriptor();
        typeDesc.AttributesList.Add(deserialized);

        using var emitter = new CollectibleDynamicEmitter("Test.JsonEdgeInvalidTypeAsm");

        var ex = Assert.ThrowsAny<Exception>(() => emitter.EmitOrGet(typeDesc, "BrokenTypeConsumer_v1"));
        Assert.True(ex is System.IO.FileNotFoundException or TypeLoadException or MissingMethodException);
    }

    [Fact]
    public void NormalizeValue_WithInvalidEnumNameInJsonElement_ThrowsArgumentException()
    {
        var jsonElement = JsonSerializer.Deserialize<JsonElement>("\"NotARealScopeValue\"", _options);

        Assert.Throws<ArgumentException>(() =>
            JsonAttributeValueConverter.NormalizeValue(jsonElement, typeof(HandlerScope)));
    }

    [Fact]
    public void EmitType_WithInvalidEnumNameInNamedProperty_ThrowsExpectedException()
    {
        var attrDesc = new AttributeDescriptor
        {
            AttributeType = typeof(PolicyRuleAttribute),
            ConstructorArguments = ["POL-ERR"],
            NamedProperties = new Dictionary<string, object?>
            {
                ["Scope"] = "NotARealScopeValue"
            }
        };

        var json = JsonSerializer.Serialize(attrDesc, _options);
        var deserialized = JsonSerializer.Deserialize<AttributeDescriptor>(json, _options)!;

        var typeDesc = DynamicTypeBuilder.Create("BrokenEnumConsumer")
            .InNamespace("DynamicEmit.Tests.JsonAttributes")
            .AsClass()
            .BuildDescriptor();
        typeDesc.AttributesList.Add(deserialized);

        using var emitter = new CollectibleDynamicEmitter("Test.JsonEdgeInvalidEnumAsm");

        var ex = Assert.ThrowsAny<Exception>(() => emitter.EmitOrGet(typeDesc, "BrokenEnumConsumer_v1"));
        Assert.True(ex is ArgumentException or MissingMethodException);
    }

    [Fact]
    public void EmitType_WithMismatchedConstructorArgumentsInJson_ThrowsMissingMethodException()
    {
        // ServiceEndpointAttribute يتوقع (string route, int timeoutSeconds)
        var attrDesc = new AttributeDescriptor
        {
            AttributeType = typeof(ServiceEndpointAttribute),
            ConstructorArguments = [12345]
        };

        var json = JsonSerializer.Serialize(attrDesc, _options);
        var deserialized = JsonSerializer.Deserialize<AttributeDescriptor>(json, _options)!;

        var typeDesc = DynamicTypeBuilder.Create("BrokenCtorConsumer")
            .InNamespace("DynamicEmit.Tests.JsonAttributes")
            .AsClass()
            .BuildDescriptor();
        typeDesc.AttributesList.Add(deserialized);

        using var emitter = new CollectibleDynamicEmitter("Test.JsonEdgeInvalidCtorAsm");

        Assert.Throws<MissingMethodException>(() => emitter.EmitOrGet(typeDesc, "BrokenCtorConsumer_v1"));
    }

    [Fact]
    public void EmitType_WithIncompatibleArrayElementInJson_ThrowsInvalidCastException()
    {
        var attrTypeName = typeof(PolicyRuleAttribute).AssemblyQualifiedName!;
        var json = $$"""
    {
      "AttributeType": "{{attrTypeName}}",
      "ConstructorArguments": ["POL-ARR"],
      "NamedProperties": {
        "AllowedRoles": [ { "nested": "object" } ]
      }
    }
    """;

        var deserialized = JsonSerializer.Deserialize<AttributeDescriptor>(json, _options)!;

        var typeDesc = DynamicTypeBuilder.Create("BrokenArrayConsumer")
            .InNamespace("DynamicEmit.Tests.JsonAttributes")
            .AsClass()
            .BuildDescriptor();
        typeDesc.AttributesList.Add(deserialized);

        using var emitter = new CollectibleDynamicEmitter("Test.JsonEdgeInvalidArrayAsm");

        var ex = Assert.ThrowsAny<Exception>(() => emitter.EmitOrGet(typeDesc, "BrokenArrayConsumer_v1"));
        Assert.True(ex is InvalidCastException or MissingMethodException);
    }
}