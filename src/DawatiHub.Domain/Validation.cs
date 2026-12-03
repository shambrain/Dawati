namespace DawatiHub.Domain;

/// <summary>
/// A validation failure identified by a stable localization key, never by English prose.
/// </summary>
public sealed record ValidationError(string Code, string Field);

public static class ValidationCodes
{
    public const string Required = "validation.required";
    public const string Duplicate = "validation.duplicate";
    public const string SerialPositive = "validation.serial.positive";
    public const string SerialWholeNumber = "validation.serial.whole";
    public const string RangeInvalid = "validation.range.invalid";
    public const string HasDependents = "validation.hasDependents";
}

public static class Validation
{
    public static IReadOnlyList<ValidationError> Category(string code, string name)
    {
        var errors = new List<ValidationError>();
        if (string.IsNullOrWhiteSpace(code))
        {
            errors.Add(new ValidationError(ValidationCodes.Required, nameof(code)));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            errors.Add(new ValidationError(ValidationCodes.Required, nameof(name)));
        }

        return errors;
    }

    public static IReadOnlyList<ValidationError> Family(string code, double serial)
    {
        var errors = new List<ValidationError>();
        if (string.IsNullOrWhiteSpace(code))
        {
            errors.Add(new ValidationError(ValidationCodes.Required, nameof(code)));
        }

        if (double.IsNaN(serial) || double.IsInfinity(serial))
        {
            errors.Add(new ValidationError(ValidationCodes.SerialPositive, nameof(serial)));
        }
        else if (serial < 1)
        {
            errors.Add(new ValidationError(ValidationCodes.SerialPositive, nameof(serial)));
        }
        else if (Math.Abs(serial - Math.Round(serial)) > 0.0000001)
        {
            errors.Add(new ValidationError(ValidationCodes.SerialWholeNumber, nameof(serial)));
        }

        return errors;
    }

    public static IReadOnlyList<ValidationError> Name(NameRecord name)
    {
        var errors = new List<ValidationError>();
        if (string.IsNullOrWhiteSpace(name.FamilyId))
        {
            errors.Add(new ValidationError(ValidationCodes.Required, nameof(name.FamilyId)));
        }

        if (string.IsNullOrWhiteSpace(name.Part1))
        {
            errors.Add(new ValidationError(ValidationCodes.Required, nameof(name.Part1)));
        }

        if (string.IsNullOrWhiteSpace(name.FullName))
        {
            errors.Add(new ValidationError(ValidationCodes.Required, nameof(name.FullName)));
        }

        if (string.IsNullOrWhiteSpace(name.HonorificPrefix))
        {
            errors.Add(new ValidationError(ValidationCodes.Required, nameof(name.HonorificPrefix)));
        }

        if (string.IsNullOrWhiteSpace(name.HonorificSuffix))
        {
            errors.Add(new ValidationError(ValidationCodes.Required, nameof(name.HonorificSuffix)));
        }

        return errors;
    }
}
