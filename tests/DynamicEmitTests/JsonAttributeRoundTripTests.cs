using DynamicEmit.Core;
using DynamicEmit.Fluent;
using DynamicEmit.Serialization;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using Xunit;

namespace DynamicEmit.Tests;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public sealed class ServiceEndpointAttribute : Attribute
{
    public ServiceEndpointAttribute(string route, int timeoutSeconds)
    {
        Route = route;
        TimeoutSeconds = timeoutSeconds;
    }

    public string Route { get; }
    public int TimeoutSeconds { get; }
    public bool RequiresAuth { get; set; }
    public string? Region;
}

public sealed class JsonAttributeRoundTripTests
{

    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        Converters = { new TypeJsonConverter() }
    };

    [Fact]
    public void EmitType_WithAttributeDeserializedFromJson_RestoresConstructorAndNamedMembers()
    {
        var originalAttr = new AttributeDescriptor
        {
            AttributeType = typeof(ServiceEndpointAttribute),
            ConstructorArguments = ["/api/orders", 30],
            NamedProperties = new Dictionary<string, object?>
            {
                ["RequiresAuth"] = true
            },
            NamedFields = new Dictionary<string, object?>
            {
                ["Region"] = "me-south-1"
            }
        };

        var json = JsonSerializer.Serialize(originalAttr, _options);
        var deserializedAttr = JsonSerializer.Deserialize<AttributeDescriptor>(json, _options)!;

        // تحقق أن القيم بعد إلغاء التسلسل تحتوي على JsonElement فعليًا
        Assert.IsType<JsonElement>(deserializedAttr.ConstructorArguments[0]);
        Assert.IsType<JsonElement>(deserializedAttr.ConstructorArguments[1]);

        var typeDesc = DynamicTypeBuilder.Create("OrdersController")
            .InNamespace("DynamicEmit.Tests.JsonAttributes")
            .AsClass()
            .BuildDescriptor();
        typeDesc.AttributesList.Add(deserializedAttr);

        using var emitter = new CollectibleDynamicEmitter("Test.JsonAttrAsm");
        var emittedType = emitter.EmitOrGet(typeDesc, "OrdersController_JsonAttr_v1");

        var appliedAttr = emittedType.GetCustomAttribute<ServiceEndpointAttribute>();
        Assert.NotNull(appliedAttr);
        Assert.Equal("/api/orders", appliedAttr.Route);
        Assert.Equal(30, appliedAttr.TimeoutSeconds);
        Assert.True(appliedAttr.RequiresAuth);
        Assert.Equal("me-south-1", appliedAttr.Region);
    }
}