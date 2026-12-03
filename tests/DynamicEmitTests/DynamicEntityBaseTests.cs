using System;
using DynamicEmit.Core;
using DynamicEmit.Fluent;
using Xunit;

namespace DynamicEmit.Tests;

public class SampleDynamicEntity : DynamicEntityBase
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? OptionalScore { get; set; }
}

public sealed class DynamicEntityBaseTests
{
    [Fact]
    public void SetAndGetPropertyValueFast_WithMatchingTypes_ReadsAndWritesDirectly()
    {
        var entity = new SampleDynamicEntity();

        entity.SetPropertyValue("Id", 42);
        entity.SetPropertyValue("Name", "OrderService");
        entity.SetPropertyValue("OptionalScore", 99);

        Assert.Equal(42, entity.GetPropertyValueFast<int>("Id"));
        Assert.Equal("OrderService", entity.GetPropertyValueFast<string>("Name"));
        Assert.Equal(99, entity.GetPropertyValueFast<int?>("OptionalScore"));
    }

    [Fact]
    public void SetPropertyValue_WithConvertibleValue_ConvertsToTargetPropertyType()
    {
        var entity = new SampleDynamicEntity();

        // تمرير نص قابل للتحويل إلى int عبر Convert.ChangeType
        entity.SetPropertyValue("Id", "128");

        Assert.Equal(128, entity.GetPropertyValueFast<int>("Id"));
    }

    [Fact]
    public void SetPropertyValue_WithNullOnNonNullableValueType_ThrowsNullReferenceException()
    {
        var entity = new SampleDynamicEntity();

        Assert.Throws<NullReferenceException>(() => entity.SetPropertyValue("Id", null));
    }

    [Fact]
    public void SetPropertyValue_WithNullOnNullableValueType_SetsNull()
    {
        var entity = new SampleDynamicEntity { OptionalScore = 10 };

        entity.SetPropertyValue("OptionalScore", null);

        Assert.Null(entity.GetPropertyValueFast<int?>("OptionalScore"));
    }

    [Fact]
    public void TrySetAndGetPropertyValue_WithMissingOrInvalidMember_ReturnsFalseWithoutThrowing()
    {
        var entity = new SampleDynamicEntity();

        Assert.False(entity.TrySetPropertyValue("NonExistentProp", 123));
        Assert.False(entity.TryGetPropertyValue("NonExistentProp", out var value));
        Assert.Null(value);
    }

    [Fact]
    public void EmittedTypeInheritingDynamicEntityBase_WorksWithFastAccessorsAndToString()
    {
        var desc = DynamicTypeBuilder.Create("EmittedCustomerEntity")
            .InNamespace("DynamicEmit.Tests.Generated")
            .AsClass(typeof(SampleDynamicEntity))
            //.InheritsFrom<SampleDynamicEntity>()
            .WithProperty<decimal>("Balance")
            .BuildDescriptor();

        using var emitter = new CollectibleDynamicEmitter("Test.DynamicEntityBaseAsm");
        var emittedType = emitter.EmitOrGet(desc, "EmittedCustomerEntity_v1");

        var instance = (SampleDynamicEntity)Activator.CreateInstance(emittedType)!;
        instance.SetPropertyValue("Id", 7);
        instance.SetPropertyValue("Name", "Esmail");
        instance.SetPropertyValue("Balance", 250.50m);

        Assert.Equal(7, instance.GetPropertyValueFast<int>("Id"));
        Assert.Equal("Esmail", instance.GetPropertyValueFast<string>("Name"));
        Assert.Equal(250.50m, instance.GetPropertyValueFast<decimal>("Balance"));

        var text = instance.ToString();
        Assert.Contains("Id = 7", text);
        Assert.Contains("Name = Esmail", text);
        Assert.Contains("Balance = 250.50", text);
    }
}

public sealed class DictionaryDynamicEntityTests
{
    [Fact]
    public void EmittedDictionaryProperties_WriteAndReadThroughBackingDictionary()
    {
        var desc = DynamicTypeBuilder.Create("DictionaryInvoiceEntity")
            .InNamespace("DynamicEmit.Tests.Generated")
            .AsClass()
            .InheritsFrom<DynamicEntityObject>()
            .WithProperty<int>("InvoiceNumber")
            .WithProperty<string>("ClientName")
            .WithProperty<decimal>("TotalAmount")
            .BuildDescriptor();

        using var emitter = new CollectibleDynamicEmitter("Test.DictionaryEntityAsm");
        var emittedType = emitter.EmitOrGet(desc, "DictionaryInvoiceEntity_v1");

        var entity = (DynamicEntityObject)Activator.CreateInstance(emittedType)!;

        // الكتابة عبر SetPropertyValue (التي تستدعي set_<Prop> المولّد بالـ IL)
        entity.SetPropertyValue("InvoiceNumber", 9001);
        entity.SetPropertyValue("ClientName", "Al-Noor Trading");
        entity.SetPropertyValue("TotalAmount", 1450.75m);

        // التحقق من وجود القيم داخل PropertiesBag مباشرةً
        Assert.Equal(9001, entity.PropertiesBag["InvoiceNumber"]);
        Assert.Equal("Al-Noor Trading", entity.PropertiesBag["ClientName"]);
        Assert.Equal(1450.75m, entity.PropertiesBag["TotalAmount"]);

        // القراءة عبر GetPropertyValueFast<T> (التي تستدعي get_<Prop> المولّد بالـ IL)
        Assert.Equal(9001, entity.GetPropertyValueFast<int>("InvoiceNumber"));
        Assert.Equal("Al-Noor Trading", entity.GetPropertyValueFast<string>("ClientName"));
        Assert.Equal(1450.75m, entity.GetPropertyValueFast<decimal>("TotalAmount"));
    }

    [Fact]
    public void EmittedDictionaryProperty_WhenMutatedDirectlyInDictionary_ReflectsInPropertyGetter()
    {
        var desc = DynamicTypeBuilder.Create("DictionarySyncEntity")
            .InNamespace("DynamicEmit.Tests.Generated")
            .AsClass()
            .InheritsFrom<DynamicEntityObject>()
            .WithProperty<string>("Status")
            .WithProperty<int>("RetryCount")
            .BuildDescriptor();

        using var emitter = new CollectibleDynamicEmitter("Test.DictionarySyncAsm");
        var emittedType = emitter.EmitOrGet(desc, "DictionarySyncEntity_v1");

        var entity = (DynamicEntityObject)Activator.CreateInstance(emittedType)!;

        // التعديل المباشر في PropertiesBag يجب أن يظهر عند قراءة الخاصية عبر IL
        entity.PropertiesBag["Status"] = "Completed";
        entity.PropertiesBag["RetryCount"] = 3;

        Assert.Equal("Completed", entity.GetPropertyValueFast<string>("Status"));
        Assert.Equal(3, entity.GetPropertyValueFast<int>("RetryCount"));
    }

    [Fact]
    public void EmittedDictionaryProperty_WhenMissingInDictionary_ReturnsDefaultWithoutThrowing()
    {
        var desc = DynamicTypeBuilder.Create("DictionaryDefaultEntity")
            .InNamespace("DynamicEmit.Tests.Generated")
            .AsClass()
            .InheritsFrom<DynamicEntityObject>()
            .WithProperty<int>("Count")
            .WithProperty<string>("Notes")
            .BuildDescriptor();

        using var emitter = new CollectibleDynamicEmitter("Test.DictionaryDefaultAsm");
        var emittedType = emitter.EmitOrGet(desc, "DictionaryDefaultEntity_v1");

        var entity = (DynamicEntityObject)Activator.CreateInstance(emittedType)!;

        Assert.Equal(0, entity.GetPropertyValueFast<int>("Count"));
        Assert.Null(entity.GetPropertyValueFast<string>("Notes"));
    }

    [Fact]
    public void EmittedDictionaryEntity_ToString_IncludesDictionaryBackedPropertyValues()
    {
        var desc = DynamicTypeBuilder.Create("DictionarySummaryEntity")
            .InNamespace("DynamicEmit.Tests.Generated")
            .AsClass()
            .InheritsFrom<DynamicEntityObject>()
            .WithProperty<string>("Code")
            .WithProperty<int>("Quantity")
            .BuildDescriptor();

        using var emitter = new CollectibleDynamicEmitter("Test.DictionarySummaryAsm");
        var emittedType = emitter.EmitOrGet(desc, "DictionarySummaryEntity_v1");

        var entity = (DynamicEntityObject)Activator.CreateInstance(emittedType)!;
        entity.SetPropertyValue("Code", "ITM-10");
        entity.SetPropertyValue("Quantity", 5);

        var output = entity.ToString();
        Assert.Contains("Code = ITM-10", output);
        Assert.Contains("Quantity = 5", output);
    }
}