using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;

namespace DynamicEmit.Core;

public static class FastDelegateFactory
{
    private static readonly ConcurrentDictionary<ConstructorInfo, Func<object>> _parameterlessCtorCache = new();
    private static readonly ConcurrentDictionary<(Type DeclaringType, string MethodName, Type[] ArgTypes), Func<object, object?[], object?>> _invokerCache = new();

    /// <summary>
    /// يبني منشئًا سريعًا بدون معاملات ويعيد الكائن كـ object (مناسب لأنواع Class وStruct).
    /// </summary>
    public static Func<object> GetParameterlessActivator(ConstructorInfo? constructor, Type targetType)
    {
        ArgumentNullException.ThrowIfNull(targetType);

        if (constructor is null)
        {
            // للـ Struct أو الأنواع ذات المنشئ الافتراضي الضمني
            var dm = new DynamicMethod(
                name: $"Ctor_{targetType.Name}_{Guid.NewGuid():N}",
                returnType: typeof(object),
                parameterTypes: Type.EmptyTypes,
                owner: typeof(FastDelegateFactory),
                skipVisibility: true);

            var il = dm.GetILGenerator();
            var local = il.DeclareLocal(targetType);
            il.Emit(OpCodes.Ldloca_S, local);
            il.Emit(OpCodes.Initobj, targetType);
            il.Emit(OpCodes.Ldloc, local);
            if (targetType.IsValueType)
                il.Emit(OpCodes.Box, targetType);
            il.Emit(OpCodes.Ret);

            return dm.CreateDelegate<Func<object>>();
        }

        return _parameterlessCtorCache.GetOrAdd(constructor, ctor =>
        {
            var dm = new DynamicMethod(
                name: $"Ctor_{ctor.DeclaringType?.Name}_{Guid.NewGuid():N}",
                returnType: typeof(object),
                parameterTypes: Type.EmptyTypes,
                owner: typeof(FastDelegateFactory),
                skipVisibility: true);

            var il = dm.GetILGenerator();
            il.Emit(OpCodes.Newobj, ctor);
            if (ctor.DeclaringType is { IsValueType: true } vt)
                il.Emit(OpCodes.Box, vt);
            il.Emit(OpCodes.Ret);

            return dm.CreateDelegate<Func<object>>();
        });
    }

    /// <summary>
    /// يربط Delegate قوي النوع لدالة معروفة التوقيع.
    /// </summary>
    public static TDelegate CreateTypedDelegate<TDelegate>(this MethodInfo method, object? target = null)
        where TDelegate : Delegate
    {
        ArgumentNullException.ThrowIfNull(method);
        return target is null
            ? method.CreateDelegate<TDelegate>()
            : method.CreateDelegate<TDelegate>(target);
    }

    /// <summary>
    /// يبني مستدعيًا ديناميكيًا سريعًا لدالة مثيلة أو ساكنة عبر مصفوفة معاملات.
    /// </summary>
    public static Func<object, object?[], object?> GetFastInvoker(MethodInfo method)
    {
        ArgumentNullException.ThrowIfNull(method);

        var declaringType = method.DeclaringType ?? typeof(object);
        var argTypes = method.GetParameters().Select(p => p.ParameterType).ToArray();
        var key = (declaringType, method.Name, argTypes);

        return _invokerCache.GetOrAdd(key, _ => BuildInvoker(method, declaringType));
    }

    private static Func<object, object?[], object?> BuildInvoker(MethodInfo method, Type declaringType)
    {
        var targetParam = Expression.Parameter(typeof(object), "target");
        var argsParam = Expression.Parameter(typeof(object?[]), "args");

        var parameters = method.GetParameters();
        var argExpressions = new Expression[parameters.Length];

        for (var i = 0; i < parameters.Length; i++)
        {
            var paramType = parameters[i].ParameterType;
            var arrayAccess = Expression.ArrayIndex(argsParam, Expression.Constant(i));
            argExpressions[i] = Expression.Convert(arrayAccess, paramType);
        }

        Expression instanceExpr = method.IsStatic
            ? Expression.Empty()
            : Expression.Convert(targetParam, declaringType);

        Expression callExpr = method.IsStatic
            ? Expression.Call(method, argExpressions)
            : Expression.Call(instanceExpr, method, argExpressions);

        Expression body;
        if (method.ReturnType == typeof(void))
        {
            body = Expression.Block(callExpr, Expression.Constant(null, typeof(object)));
        }
        else
        {
            body = Expression.Convert(callExpr, typeof(object));
        }

        var lambda = Expression.Lambda<Func<object, object?[], object?>>(body, targetParam, argsParam);
        return lambda.Compile();
    }
}