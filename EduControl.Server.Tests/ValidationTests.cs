using EduControl.Server.Services;
using EduControl.Server.Validations;

namespace EduControl.Server.Tests;

public sealed class ValidationTests
{
    [Fact]
    public void BaseServiceReturnsEveryInvalidField()
    {
        var service = new TestService();

        var exception = Assert.Throws<ValidationException>(() => service.Validate());

        Assert.Equal(2, exception.Errors.Count);
        Assert.Contains(exception.Errors, error => error.Field == "nome");
        Assert.Contains(exception.Errors, error => error.Field == "email");
    }

    private sealed class TestService : BaseService
    {
        public void Validate()
        {
            AddError("nome", "Nome inválido.");
            AddError("email", "E-mail inválido.");
            ThrowIfInvalid();
        }
    }
}
