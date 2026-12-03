using System;
using System.Collections.Concurrent;
using System.Reflection;
using System.Reflection.Emit;

namespace DynamicEmit.Core;

public sealed class CollectibleDynamicEmitter : DynamicEmitterBase
{
    private readonly AssemblyBuilder _assemblyBuilder;
    private readonly ModuleBuilder _moduleBuilder;
    private readonly ConcurrentDictionary<string, Type> _typeCache = new();

    public CollectibleDynamicEmitter(string assemblyName = "DynamicEmit.DynamicAssembly")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assemblyName);
        var asmName = new AssemblyName(assemblyName);
        _assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(asmName, AssemblyBuilderAccess.Run);
        _moduleBuilder = _assemblyBuilder.DefineDynamicModule("MainModule");
    }

    protected override Type EmitOrGetCore(TypeDescriptor descriptor, string cacheKey)
    {
        return _typeCache.GetOrAdd(cacheKey, _ =>
        {
            var fullTypeName = EmitTypeDefinition(_moduleBuilder, descriptor).FullName ?? descriptor.Name;
            return _moduleBuilder.GetType(fullTypeName, throwOnError: true,true)
                ?? _assemblyBuilder.GetType(fullTypeName, throwOnError: true)!;
        });
    }

    protected override void DisposeCore()
    {
        _typeCache.Clear();
    }
}