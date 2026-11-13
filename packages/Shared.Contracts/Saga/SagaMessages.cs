namespace Shared.Contracts.Saga;

public record ReserveQuota(Guid SagaId, Guid UserId, long SizeBytes);

public record QuotaReserved(Guid SagaId);

public record QuotaRejected(Guid SagaId);

public record ReleaseQuota(Guid SagaId);
