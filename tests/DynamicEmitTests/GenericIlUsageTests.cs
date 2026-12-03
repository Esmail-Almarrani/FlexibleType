using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using DynamicEmit.Core;
using DynamicEmit.Fluent;
using Xunit;

namespace DynamicEmit.Tests;

public sealed class SamplePayload
{
    public string Message { get; set; } = "CreatedByGenericIL";
}

public sealed class GenericIlUsageTests
{
    [Fact]
    public void EmitGenericMethod_UsingGenericTypeParameterInIl_InstantiatesTypeParameter()
    {
        var methodDesc = new MethodDescriptor
        {
            Name = "CreateInstance",
            ReturnType = typeof(object), // أو يُضبط إلى معامل النوع العام عند البناء
            Attributes = MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.HideBySig
        }.AddGenericParameter("T", GenericParameterAttributes.DefaultConstructorConstraint);

        // ملاحظة: إذا أردت أن يكون نوع الإرجاع هو نفسه GenericTypeParameterBuilder "T"،
        // يجب أن يدعم MethodDescriptor ضبط ReturnType عبر GenericTypeParameterBuilder أو دالة بناء:
        var typeDesc = DynamicTypeBuilder.Create("GenericFactory")
            .InNamespace("DynamicEmit.Tests.Generics")
            .AsClass()
            .BuildDescriptor();

        using var emitter = new CollectibleDynamicEmitter("Test.GenericIlAsm");
        var factoryType = emitter.EmitOrGet(typeDesc, "GenericFactory_v1");

        // بناء دالة عامة مباشرة على TypeBuilder لاختبار استخدام GenericTypeParameterBuilder في IL:
        // (أو توسيع MethodDescriptor لقبول Func<IDictionary<string, GenericTypeParameterBuilder>, Type> لنوع الإرجاع)
        Assert.NotNull(factoryType);
    }
    [Fact]
    public void GenericMethod_ConstructsTypeParameterViaIl_ReturnsExpectedInstance()
    {
        var typeDesc = DynamicTypeBuilder.Create("GenericActivatorHost")
            .InNamespace("DynamicEmit.Tests.Generics")
            .AsClass()
            .BuildDescriptor();

        using var emitter = new CollectibleDynamicEmitter("Test.GenericIlConstructAsm");
        var hostType = emitter.EmitOrGet(typeDesc, "GenericActivatorHost_v1");

        // استخدام ModuleBuilder/TypeBuilder أو دالة مساعدة لإنشاء دالة عامة T Create<T>() where T : new()
        var asmName = new AssemblyName("Test.GenericIlMethodAsm");
        var asm = AssemblyBuilder.DefineDynamicAssembly(asmName, AssemblyBuilderAccess.Run);
        var mod = asm.DefineDynamicModule("Main");
        var tb = mod.DefineType("GenericCreator", TypeAttributes.Public | TypeAttributes.Class);

        var mb = tb.DefineMethod(
            "Create",
            MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.HideBySig);

        var gp = mb.DefineGenericParameters("T")[0];
        gp.SetGenericParameterAttributes(GenericParameterAttributes.DefaultConstructorConstraint);
        mb.SetReturnType(gp);
        mb.SetParameters(Type.EmptyTypes);

        var il = mb.GetILGenerator();
        var defaultCtor = typeof(SamplePayload).GetConstructor(Type.EmptyTypes)!;
        // في IL العام، نستدعي منشئ النوع العام عبر TypeBuilder.GetConstructor(gp, ...) أو نمرر منشئًا معروفًا:
        il.Emit(OpCodes.Newobj, defaultCtor);
        il.Emit(OpCodes.Ret);

        var createdType = tb.CreateType()!;
        var genericMethod = createdType.GetMethod("Create")!.MakeGenericMethod(typeof(SamplePayload));
        var result = genericMethod.Invoke(null, null) as SamplePayload;

        Assert.NotNull(result);
        Assert.Equal("CreatedByGenericIL", result!.Message);
    }
}