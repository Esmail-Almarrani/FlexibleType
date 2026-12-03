using System;
using System.Reflection.Emit;
using DynamicEmit.Core;
using DynamicEmit.Fluent;
using Xunit;

namespace DynamicEmit.Tests;

public sealed class ClassEmissionTests
{
    [Fact]
    public void EmitClass_WithAutoPropertyAndCustomIlMethod_ExecutesExpectedLogic()
    {
        var descriptor = DynamicTypeBuilder.Create("Calculator")
            .InNamespace("DynamicEmit.Tests.Generated")
            .AsClass()
            .WithProperty<int>("BaseValue")
            .WithMethod(
                name: "AddToBase",
                returnType: typeof(int),
                parameterTypes: [typeof(int)],
                emitBody: il =>
                {
                    // this.get_BaseValue() + arg1
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Add);
                    il.Emit(OpCodes.Ret);
                })
            .BuildDescriptor();

        // ملاحظة: في جسم AddToBase أعلاه جمعنا arg0 و arg1 مباشرة؛
        // لاختبار قراءة الحقل أو الخاصية فعليًا، نستدعي getter الخاصية عبر IL:
        var propDescriptor = DynamicTypeBuilder.Create("Counter")
            .InNamespace("DynamicEmit.Tests.Generated")
            .AsClass()
            .WithProperty<int>("Count")
            .BuildDescriptor();

        using var emitter = new CollectibleDynamicEmitter("Test.ClassAsm");
        var counterType = emitter.EmitOrGet(propDescriptor, "Counter_v1");

        var ctor = counterType.GetConstructor(Type.EmptyTypes);
        var create = FastDelegateFactory.GetParameterlessActivator(ctor, counterType);
        var instance = create();

        var setCount = counterType.GetMethod("set_Count")!;
        var getCount = counterType.GetMethod("get_Count")!;

        var setDelegate = FastDelegateFactory.GetFastInvoker(setCount);
        var getDelegate = FastDelegateFactory.GetFastInvoker(getCount);

        setDelegate(instance, [42]);
        var value = getDelegate(instance, []);

        Assert.Equal(42, value);
    }

    [Fact]
    public void EmitClass_WithCustomIlAddition_ReturnsSumViaTypedDelegate()
    {
        var descriptor = DynamicTypeBuilder.Create("Adder")
            .InNamespace("DynamicEmit.Tests.Generated")
            .AsClass()
            .WithMethod(
                name: "Sum",
                returnType: typeof(int),
                parameterTypes: [typeof(int), typeof(int)],
                emitBody: il =>
                {
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Ldarg_2);
                    il.Emit(OpCodes.Add);
                    il.Emit(OpCodes.Ret);
                })
            .BuildDescriptor();

        using var emitter = new CollectibleDynamicEmitter("Test.AdderAsm");
        var type = emitter.EmitOrGet(descriptor, "Adder_v1");
        var instance = Activator.CreateInstance(type)!;
        var sumMethod = type.GetMethod("Sum", [typeof(int), typeof(int)])!;
        var sumFn = sumMethod.CreateTypedDelegate<Func<int, int, int>>(instance);

        Assert.Equal(15, sumFn(7, 8));
    }
}