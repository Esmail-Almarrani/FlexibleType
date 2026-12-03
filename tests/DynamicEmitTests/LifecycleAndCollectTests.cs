using System;
using System.Runtime.CompilerServices;
using DynamicEmit.Core;
using DynamicEmit.Fluent;
using Xunit;

namespace DynamicEmit.Tests;

public sealed class LifecycleAndCollectTests
{
    [Fact]
    public void EmitOrGet_WithSameCacheKey_ReturnsSameTypeInstance()
    {
        var desc = DynamicTypeBuilder.Create("CachedItem")
            .InNamespace("DynamicEmit.Tests.Generated")
            .AsClass()
            .BuildDescriptor();

        using var emitter = new CollectibleDynamicEmitter("Test.CacheAsm");
        var t1 = emitter.EmitOrGet(desc, "CachedItem_key");
        var t2 = emitter.EmitOrGet(desc, "CachedItem_key");

        Assert.Same(t1, t2);
    }

    [Fact]
    public void Emitter_DisposedAndDereferenced_AllowsGarbageCollectionOfType()
    {
        var weakRef = CreateAndDisposeEmitter();

        for (var i = 0; i < 20 && weakRef.IsAlive; i++)
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
        }

        Assert.False(weakRef.IsAlive);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateAndDisposeEmitter()
    {
        var desc = DynamicTypeBuilder.Create("EphemeralType")
            .InNamespace("DynamicEmit.Tests.Generated")
            .AsClass()
            .WithProperty<int>("Id")
            .BuildDescriptor();

        var emitter = new PersistedCollectibleDynamicEmitter("Test.EphemeralAsm");
        var emittedType = emitter.EmitOrGet(desc, "Ephemeral_v1");
        var weak = new WeakReference(emittedType, trackResurrection: false);

        emitter.Dispose();
        return weak;
    }
}