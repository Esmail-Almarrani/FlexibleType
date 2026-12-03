using System.Reflection;

namespace DynamicEmit.Serialization;

public sealed class SerializableMethod
{
    public string Name { get; set; } = string.Empty;
    public string ReturnTypeAssemblyQualifiedName { get; set; } = typeof(void).AssemblyQualifiedName!;
    public List<string> ParameterTypeAssemblyQualifiedNames { get; set; } = [];
    public MethodAttributes Attributes { get; set; } = MethodAttributes.Public | MethodAttributes.HideBySig;

    /// <summary>
    /// معرّف منطقي يربط الدالة بمُنشئ IL مسجّل في Emitter وقت التشغيل دون تضمين Delegate داخل JSON.
    /// </summary>
    public string? BodyHandlerKey { get; set; }

    public List<SerializableGenericParameter> GenericParameters { get; set; } = [];
    public List<AttributeDescriptorModel> AttributesList { get; set; } = [];
}
