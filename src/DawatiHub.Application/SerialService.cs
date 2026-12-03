using DawatiHub.Domain;

namespace DawatiHub.Application;

public sealed class SerialService(IDataStore store, IClock clock)
{
    public async Task<RenumberPlan> PreviewAsync(string categoryId, CancellationToken ct = default)
    {
        var families = await store.GetFamiliesAsync(categoryId, includeArchived: false, cancellationToken: ct);
        return SerialNumbering.Plan(categoryId, families.Select(f => f.Family));
    }

    public async Task<NumberingDiagnostics> DiagnoseAsync(string categoryId, CancellationToken ct = default)
    {
        var families = await store.GetFamiliesAsync(categoryId, includeArchived: false, cancellationToken: ct);
        return NumberingDiagnosticsAnalyzer.Analyze(categoryId, families.Select(f => f.Family));
    }

    /// <summary>
    /// Applies a previewed renumber in a single transaction and records the exact
    /// old-to-new mapping so it can be undone.
    /// </summary>
    public async Task<OperationResult<RenumberBatch>> ApplyAsync(RenumberPlan plan, CancellationToken ct = default)
    {
        if (plan.IsNoOp)
        {
            return OperationResult<RenumberBatch>.Ok(
                new RenumberBatch(Guid.NewGuid().ToString("N"), plan.CategoryId, clock.UtcNow, plan.Changes, false));
        }

        var batch = new RenumberBatch(
            Guid.NewGuid().ToString("N"),
            plan.CategoryId,
            clock.UtcNow,
            plan.Changes,
            false);

        await store.ApplyRenumberAsync(plan.CategoryId, batch, ct);
        await AuditAsync(
            "serial.renumber",
            plan.CategoryId,
            $"Renumbered {plan.Changes.Count} families; {plan.ChangedCount} changed. Batch {batch.Id}.",
            ct);

        return OperationResult<RenumberBatch>.Ok(batch);
    }

    public async Task<RenumberBatch?> GetUndoCandidateAsync(CancellationToken ct = default)
        => await store.GetLastRenumberBatchAsync(ct);

    /// <summary>
    /// Restores the exact serials that existed before the batch. Refuses if the data
    /// changed since the batch was applied, so an undo can never corrupt newer work.
    /// </summary>
    public async Task<OperationResult> UndoAsync(string batchId, CancellationToken ct = default)
    {
        var batch = await store.GetRenumberBatchAsync(batchId, ct);
        if (batch is null || batch.IsUndone)
        {
            return OperationResult.Fail(new ValidationError(ValidationCodes.Required, nameof(batchId)));
        }

        var families = await store.GetFamiliesAsync(batch.CategoryId, includeArchived: true, cancellationToken: ct);
        var byId = families.Select(f => f.Family).ToDictionary(f => f.Id, StringComparer.Ordinal);

        foreach (var change in batch.Changes)
        {
            if (!byId.TryGetValue(change.FamilyId, out var family))
            {
                return OperationResult.Fail(new ValidationError(ValidationCodes.HasDependents, nameof(batchId)));
            }

            if (Math.Abs(family.Serial - change.NewSerial) > 0.0000001)
            {
                return OperationResult.Fail(new ValidationError(ValidationCodes.HasDependents, nameof(batchId)));
            }
        }

        var reverse = new RenumberBatch(
            batch.Id + "-undo",
            batch.CategoryId,
            clock.UtcNow,
            batch.Changes.Select(c => new SerialChange(c.FamilyId, c.FamilyCode, c.NewSerial, c.OldSerial)).ToList(),
            false);

        await store.ApplyRenumberAsync(batch.CategoryId, reverse, ct);
        await store.MarkRenumberBatchUndoneAsync(batch.Id, ct);
        await AuditAsync("serial.undo", batch.CategoryId, $"Undid renumber batch {batch.Id}.", ct);
        return OperationResult.Ok();
    }

    private Task AuditAsync(string action, string entityId, string summary, CancellationToken ct)
        => store.InsertAuditAsync(new AuditEntry
        {
            OccurredAt = clock.UtcNow,
            Action = action,
            EntityType = "Category",
            EntityId = entityId,
            Summary = summary
        }, ct);
}
