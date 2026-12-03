using System.Text.Json;
using System.Reflection.Emit;
using DynamicEmit.Core;
using DynamicEmit.Serialization;

var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true
};

var serializableDesc = new SerializableTypeDescriptor
{
    Name = "DynamicCalculator",
    Namespace = "Generated.Contracts",
    Kind = SerializableDynamicKind.Class,
    Properties =
    [
        new SerializableProperty
        {
            Name = "Offset",
            PropertyTypeAssemblyQualifiedName = typeof(int).AssemblyQualifiedName!
        }
    ],
    Methods =
    [
        new SerializableMethod
        {
            Name = "AddTwoNumbers",
            ReturnTypeAssemblyQualifiedName = typeof(int).AssemblyQualifiedName!,
            ParameterTypeAssemblyQualifiedNames =
            [
                typeof(int).AssemblyQualifiedName!,
                typeof(int).AssemblyQualifiedName!
            ],
            BodyHandlerKey = "add_two_ints"
        }
    ]
};

// 1. تسلسل الوصف إلى JSON
string json = JsonSerializer.Serialize(serializableDesc, jsonOptions);

// 2. إلغاء التسلسل من JSON
var restoredDesc = JsonSerializer.Deserialize<SerializableTypeDescriptor>(json, jsonOptions)!;

// 3. تسجيل منطق IL وربطه بالوصف وقت التشغيل
var registry = new IlBodyRegistry()
    .Register("add_two_ints", il =>
    {
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Ldarg_2);
        il.Emit(OpCodes.Add);
        il.Emit(OpCodes.Ret);
    });

var runtimeDesc = restoredDesc.ToRuntimeDescriptor(registry);

using var emitter = new CollectibleDynamicEmitter("Serialized.DynamicAsm");
var emittedType = emitter.EmitOrGet(runtimeDesc, "DynamicCalculator_v1");