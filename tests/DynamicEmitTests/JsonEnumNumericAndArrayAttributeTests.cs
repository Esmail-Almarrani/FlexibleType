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
public sealed class PolicyRuleAttribute : Attribute
{
    public PolicyRuleAttribute(string ruleCode)
    {
        RuleCode = ruleCode;
    }

    public string RuleCode { get; }
    public HandlerScope Scope { get; set; }
    public string[] AllowedRoles { get; set; } = [];
}

public sealed class JsonEnumNumericAndArrayAttributeTests
{
    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        Converters = { new TypeJsonConverter() }
    };
    [Fact]
    public void EmitType_WithNumericEnumAndArrayAttributePropertiesFromJson_RestoresBothValues()
    {
        var originalAttr = new AttributeDescriptor
        {
            AttributeType = typeof(PolicyRuleAttribute),
            ConstructorArguments = ["POL-01"],
            NamedProperties = new Dictionary<string, object?>
            {
                // قيمة رقمية للـ Enum (HandlerScope.Admin = 2)
                ["Scope"] = 2,
                ["AllowedRoles"] = new[] { "Admin", "Auditor" }
            }
        };

        var json = JsonSerializer.Serialize(originalAttr, _options);
        var deserializedAttr = JsonSerializer.Deserialize<AttributeDescriptor>(json, _options)!;

        Assert.IsType<JsonElement>(deserializedAttr.NamedProperties["Scope"]);
        Assert.IsType<JsonElement>(deserializedAttr.NamedProperties["AllowedRoles"]);

        var typeDesc = DynamicTypeBuilder.Create("AuditPolicyHandler")
            .InNamespace("DynamicEmit.Tests.JsonAttributes")
            .AsClass()
            .BuildDescriptor();
        typeDesc.AttributesList.Add(deserializedAttr);

        using var emitter = new CollectibleDynamicEmitter("Test.JsonEnumNumericArrayAttrAsm");
        var emittedType = emitter.EmitOrGet(typeDesc, "AuditPolicyHandler_v1");

        var appliedAttr = emittedType.GetCustomAttribute<PolicyRuleAttribute>();
        Assert.NotNull(appliedAttr);
        Assert.Equal("POL-01", appliedAttr.RuleCode);
        Assert.Equal(HandlerScope.Admin, appliedAttr.Scope);
        Assert.Equal(["Admin", "Auditor"], appliedAttr.AllowedRoles);
    }
}