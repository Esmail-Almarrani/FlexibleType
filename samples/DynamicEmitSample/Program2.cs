using DynamicEmit;
using DynamicEmit.Core;
using DynamicEmit.Fluent;
using System.Reflection;
using System.Reflection.Emit;

var desc = DynamicTypeBuilder.Create("MathBox")
    .InNamespace("Generated.Calc")
    .AsClass()
    .WithMethod(
        name: "Add",
        returnType: typeof(int),
        parameterTypes: [typeof(int), typeof(int)],
        emitBody: il =>
        {
            il.Emit(OpCodes.Ldarg_1); // المعامل الأول a
            il.Emit(OpCodes.Ldarg_2); // المعامل الثاني b
            il.Emit(OpCodes.Add);    // جمعهما على المكدس
            il.Emit(OpCodes.Ret);    // إرجاع النتيجة
        })
    .BuildDescriptor();

using var emitter = new CollectibleDynamicEmitter();
var mathType = emitter.EmitOrGet(desc, "MathBox_v1");
var instance = Activator.CreateInstance(mathType)!;
var addMethod = mathType.GetMethod("Add")!;
var sum = addMethod.Invoke(instance, [10, 25]); // 35

Console.WriteLine(sum);

var defaultCtor = mathType.GetConstructor(Type.EmptyTypes);
var createInstance = FastDelegateFactory.GetParameterlessActivator(defaultCtor, mathType);

var obj1 = createInstance();
var obj2 = createInstance();


var addMethod2 = mathType.GetMethod("Add", [typeof(int), typeof(int)])!;
var addDelegate = addMethod2.CreateTypedDelegate<Func<int, int, int>>(instance);

int result = addDelegate(12, 8); // 20 بدون MethodInfo.Invoke

var invoker = FastDelegateFactory.GetFastInvoker(addMethod2);
var boxedResult = invoker(instance, [12, 8]); // 20

Console.ReadKey();
