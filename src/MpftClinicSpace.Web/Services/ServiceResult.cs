namespace MpftClinicSpace.Web.Services;

/// <summary>
/// The outcome of a service operation that can fail validation. Error keys match
/// form field names so controllers can copy them straight into ModelState.
/// </summary>
public sealed class ServiceResult<T>
{
    private ServiceResult(T? value, IReadOnlyDictionary<string, string> errors)
    {
        Value = value;
        Errors = errors;
    }

    public T? Value { get; }

    public IReadOnlyDictionary<string, string> Errors { get; }

    public bool Succeeded => Errors.Count == 0;

    public static ServiceResult<T> Success(T value) => new(value, new Dictionary<string, string>());

    public static ServiceResult<T> Failure(IDictionary<string, string> errors)
    {
        if (errors.Count == 0)
        {
            throw new ArgumentException("A failure must contain at least one error.", nameof(errors));
        }

        return new ServiceResult<T>(default, new Dictionary<string, string>(errors));
    }
}
