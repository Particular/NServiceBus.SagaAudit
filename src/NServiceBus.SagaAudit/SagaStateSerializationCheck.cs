namespace NServiceBus.SagaAudit
{
    using System;
    using System.Collections.Generic;

    static class SagaStateSerializationCheck
    {
        public static IEnumerable<string> FindFailures(IEnumerable<Type> sagaDataTypes, SagaStateSerializer sagaStateSerializer)
        {
            foreach (var sagaDataType in sagaDataTypes)
            {
                string? failure = null;
                try
                {
                    _ = sagaStateSerializer.GetTypeInfo(sagaDataType);
                }
                catch (Exception exception)
                {
                    failure = $"The saga state of the saga data type '{sagaDataType.FullName}' cannot be serialized, so processing messages for that saga fails. {exception.Message}";
                }

                if (failure is not null)
                {
                    yield return failure;
                }
            }
        }
    }
}
