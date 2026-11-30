namespace NServiceBus.SagaAudit.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using NUnit.Framework;

    [TestFixture]
    public partial class SagaStateSerializationCheckTests
    {
        [Test]
        public void Should_accept_saga_data_with_default_options() =>
            Assert.That(FindFailures([typeof(PlainSagaData)], null), Is.Empty);

        [Test]
        public void Should_accept_saga_data_with_metadata_from_the_serializer_options() =>
            Assert.That(FindFailures([typeof(PlainSagaData)], SerializationCheckSagaDataJsonContext.Default.Options), Is.Empty);

        [Test]
        public void Should_report_saga_data_without_metadata_in_the_serializer_options() =>
            Assert.That(FindFailures([typeof(PlainSagaData)], SerializationCheckOtherJsonContext.Default.Options).Single(), Does.Contain(typeof(PlainSagaData).FullName).And.Contain("No JSON metadata"));

        [Test]
        public void Should_report_an_invalid_contract_instead_of_throwing() =>
            Assert.That(FindFailures([typeof(SagaDataWithCollidingNames)], null).Single(), Does.Contain(typeof(SagaDataWithCollidingNames).FullName).And.Contain("cannot be serialized"));

        // Shape and naming are display concerns the user may choose deliberately, so they are not reported
        [Test]
        public void Should_not_report_saga_data_serialized_by_a_converter_in_the_options() =>
            Assert.That(FindFailures([typeof(PlainSagaData)], new JsonSerializerOptions { Converters = { new WriteAsStringConverter() } }), Is.Empty);

        [Test]
        public void Should_not_report_saga_data_serialized_by_a_converter_attribute() =>
            Assert.That(FindFailures([typeof(SagaDataWithTypeLevelConverter)], null), Is.Empty);

        [Test]
        public void Should_not_report_saga_data_that_serializes_as_an_array() =>
            Assert.That(FindFailures([typeof(EnumerableSagaData)], null), Is.Empty);

        [Test]
        public void Should_not_report_standard_properties_renamed_by_a_naming_policy() =>
            Assert.That(FindFailures([typeof(PlainSagaData)], new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }), Is.Empty);

        [Test]
        public void Should_not_report_a_standard_property_renamed_by_an_attribute() =>
            Assert.That(FindFailures([typeof(SagaDataWithRenamedId)], null), Is.Empty);

        [Test]
        public void Should_not_modify_options_shared_with_other_components()
        {
            var reflectionOptions = new JsonSerializerOptions();
            var resolverOptions = new JsonSerializerOptions { TypeInfoResolver = SerializationCheckSagaDataJsonContext.Default };

            _ = FindFailures([typeof(PlainSagaData)], reflectionOptions).ToList();
            _ = FindFailures([typeof(PlainSagaData)], resolverOptions).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(reflectionOptions.IsReadOnly, Is.False);
                Assert.That(reflectionOptions.TypeInfoResolver, Is.Null);
                Assert.That(resolverOptions.IsReadOnly, Is.False);
            }

            Assert.DoesNotThrow(() => reflectionOptions.Converters.Add(new WriteAsStringConverter()));
        }

        static IEnumerable<string> FindFailures(IEnumerable<Type> sagaDataTypes, JsonSerializerOptions? options) =>
            SagaStateSerializationCheck.FindFailures(sagaDataTypes, new SagaStateSerializer(options));

        public class PlainSagaData : ContainSagaData
        {
            public Guid DataId { get; set; }
        }

        [JsonConverter(typeof(WriteAsStringConverter))]
        public class SagaDataWithTypeLevelConverter : ContainSagaData;

        public class EnumerableSagaData : ContainSagaData, IEnumerable<int>
        {
            public IEnumerator<int> GetEnumerator() => Enumerable.Empty<int>().GetEnumerator();

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        class WriteAsStringConverter : JsonConverter<ContainSagaData>
        {
            public override bool CanConvert(Type typeToConvert) => typeof(ContainSagaData).IsAssignableFrom(typeToConvert);

            public override ContainSagaData Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => throw new NotSupportedException();

            public override void Write(Utf8JsonWriter writer, ContainSagaData value, JsonSerializerOptions options) => writer.WriteStringValue(value.Id.ToString());
        }

        [JsonSerializable(typeof(PlainSagaData))]
        partial class SerializationCheckSagaDataJsonContext : JsonSerializerContext;

        [JsonSerializable(typeof(Guid))]
        partial class SerializationCheckOtherJsonContext : JsonSerializerContext;

        public class SagaDataWithCollidingNames : ContainSagaData
        {
            [JsonPropertyName("same")]
            public int First { get; set; }

            [JsonPropertyName("same")]
            public int Second { get; set; }
        }

        public class SagaDataWithRenamedId : ContainSagaData
        {
            [JsonPropertyName("sagaId")]
            public override Guid Id { get; set; }
        }
    }
}
