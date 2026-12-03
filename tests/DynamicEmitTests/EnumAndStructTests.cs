using System;
using System.Reflection;
using DynamicEmit.Core;
using DynamicEmit.Fluent;
using Xunit;

namespace DynamicEmit.Tests;

public sealed class EnumAndStructTests
{
    [Fact]
    public void EmitFlagsEnum_SupportsBitwiseCombinationsAndFlagsAttribute()
    {
        var desc = DynamicTypeBuilder.Create("Permissions")
            .InNamespace("DynamicEmit.Tests.Generated")
            .AsEnum(typeof(int), flags: true)
            .WithEnumMember("None", 0)
            .WithEnumMember("Read", 1)
            .WithEnumMember("Write", 2)
            .WithEnumMember("Execute", 4)
            .BuildDescriptor();

        using var emitter = new CollectibleDynamicEmitter("Test.EnumAsm");
        var enumType = emitter.EmitOrGet(desc, "Permissions_v1");

        Assert.True(enumType.IsEnum);
        Assert.NotNull(enumType.GetCustomAttribute<FlagsAttribute>());

        var read = Enum.ToObject(enumType, 1);
        var write = Enum.ToObject(enumType, 2);
        var combined = Enum.ToObject(enumType, Convert.ToInt32(read) | Convert.ToInt32(write));

        Assert.Equal("Read, Write", combined.ToString());
    }

    [Fact]
    public void EmitStruct_BehavesAsValueType()
    {
        var desc = DynamicTypeBuilder.Create("Point2D")
            .InNamespace("DynamicEmit.Tests.Generated")
            .AsStruct()
            .WithProperty<int>("X")
            .WithProperty<int>("Y")
            .BuildDescriptor();

        using var emitter = new CollectibleDynamicEmitter("Test.StructAsm");
        var structType = emitter.EmitOrGet(desc, "Point2D_v1");

        Assert.True(structType.IsValueType);
        Assert.False(structType.IsClass);

        var instance = Activator.CreateInstance(structType)!;
        structType.GetProperty("X")!.SetValue(instance, 10);
        structType.GetProperty("Y")!.SetValue(instance, 20);

        Assert.Equal(10, structType.GetProperty("X")!.GetValue(instance));
        Assert.Equal(20, structType.GetProperty("Y")!.GetValue(instance));
    }
}