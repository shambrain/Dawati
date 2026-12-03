using DawatiHub.Domain;

namespace DawatiHub.Application;

public sealed record OperationResult(bool Success, IReadOnlyList<ValidationError> Errors)
{
    public static OperationResult Ok() => new(true, Array.Empty<ValidationError>());
    public static OperationResult Fail(params ValidationError[] errors) => new(false, errors);
    public static OperationResult Fail(IReadOnlyList<ValidationError> errors) => new(false, errors);
}

public sealed record OperationResult<T>(bool Success, T? Value, IReadOnlyList<ValidationError> Errors)
{
    public static OperationResult<T> Ok(T value) => new(true, value, Array.Empty<ValidationError>());
    public static OperationResult<T> Fail(params ValidationError[] errors) => new(false, default, errors);
    public static OperationResult<T> Fail(IReadOnlyList<ValidationError> errors) => new(false, default, errors);
}

public sealed record StoreStatistics(
    int Categories,
    int Families,
    int Names,
    int SelectedNames,
    int ArchivedFamilies,
    int ArchivedNames);

public sealed record StoreIntegrity(bool Ok, string Details);

public sealed record ImpactPreview(
    int Families,
    int Names,
    IReadOnlyList<string> FamilyCodes);
