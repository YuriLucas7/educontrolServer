namespace EduControl.Server.Validations;

public class ValidationException : Exception
{
    public IReadOnlyList<ValidationError> Errors { get; }

    public ValidationException(IReadOnlyList<ValidationError> errors)
        : base("Ocorreram erros de validação.")
    {
        Errors = errors;
    }
}
