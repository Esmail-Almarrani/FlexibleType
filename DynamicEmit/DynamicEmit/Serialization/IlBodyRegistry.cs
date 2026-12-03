using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using DynamicEmit.Core;

namespace DynamicEmit.Serialization;

public sealed class IlBodyRegistry
{
    private readonly Dictionary<string, Action<ILGenerator>> _handlers = new(StringComparer.Ordinal);

    public IlBodyRegistry Register(string key, Action<ILGenerator> bodyEmitter)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(bodyEmitter);
        _handlers[key] = bodyEmitter;
        return this;
    }

    public bool TryGet(string? key, out Action<ILGenerator>? bodyEmitter)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            bodyEmitter = null;
            return false;
        }

        return _handlers.TryGetValue(key, out bodyEmitter);
    }
}
