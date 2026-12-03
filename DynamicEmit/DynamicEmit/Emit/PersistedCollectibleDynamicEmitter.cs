using System;
using System.Collections.Concurrent;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;

namespace DynamicEmit.Core;

public sealed class PersistedCollectibleDynamicEmitter : DynamicEmitterBase
{
    private readonly PersistedAssemblyBuilder _assemblyBuilder;
    private readonly ModuleBuilder _moduleBuilder;
    private readonly CollectibleLoadContext _loadContext;
    private readonly ConcurrentDictionary<string, string> _typeNameCache = new();
    private readonly Lock _syncLock = new();

    private Assembly? _loadedAssembly;
    private bool _metadataDirty = true;

    private sealed class CollectibleLoadContext(string name) : AssemblyLoadContext(name, isCollectible: true)
    {
        protected override Assembly? Load(AssemblyName assemblyName) => null;
    }

    public PersistedCollectibleDynamicEmitter(string assemblyName = "DynamicEmit.DynamicAssembly")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assemblyName);
        _loadContext = new CollectibleLoadContext(assemblyName);
        _assemblyBuilder = new PersistedAssemblyBuilder(new AssemblyName(assemblyName), typeof(object).Assembly);
        _moduleBuilder = _assemblyBuilder.DefineDynamicModule("MainModule");
    }

    protected override Type EmitOrGetCore(TypeDescriptor descriptor, string cacheKey)
    {
        lock (_syncLock)
        {
            if (!_typeNameCache.TryGetValue(cacheKey, out var fullTypeName))
            {
                fullTypeName = EmitTypeDefinition(_moduleBuilder, descriptor).FullName ?? descriptor.Name;
                _typeNameCache[cacheKey] = fullTypeName;
                _metadataDirty = true;
            }

            var assembly = EnsureLoadedAssembly();
            return assembly.GetType(fullTypeName, throwOnError: true)!;
        }
    }

    private Assembly EnsureLoadedAssembly()
    {
        if (!_metadataDirty && _loadedAssembly is not null)
            return _loadedAssembly;

        using var stream = new MemoryStream();
        _assemblyBuilder.Save(stream);
        stream.Position = 0;

        _loadedAssembly = _loadContext.LoadFromStream(stream);
        _metadataDirty = false;
        return _loadedAssembly;
    }

    protected override void DisposeCore()
    {
        lock (_syncLock)
        {
            _typeNameCache.Clear();
            _loadedAssembly = null;
            _loadContext.Unload();
        }
    }
}