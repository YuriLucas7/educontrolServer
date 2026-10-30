using EduControl.Server.Validations;

namespace EduControl.Server.Services;

public abstract class BaseService
{
    private readonly List<ValidationError> _errors = [];

    protected void AddError(string field, string error) =>
        _errors.Add(new ValidationError(field, error));

    protected void ThrowIfInvalid()
    {
        if (_errors.Count > 0)
            throw new ValidationException(_errors.ToArray());
    }
}
