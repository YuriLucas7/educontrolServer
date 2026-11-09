using System.Net;
using Npgsql;

namespace EduControl.Server.Validations;

public sealed class ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            await WriteError(context, exception);
        }
    }

    private async Task WriteError(HttpContext context, Exception exception)
    {
        var (status, body) = exception switch
        {
            ValidationException ex => (HttpStatusCode.BadRequest, (object)new { message = ex.Message, errors = ex.Errors }),
            NotFoundException ex => (HttpStatusCode.NotFound, new { message = ex.Message }),
            ForbiddenException ex => (HttpStatusCode.Forbidden, new { message = ex.Message }),
            UnauthorizedException ex => (HttpStatusCode.Unauthorized, new { message = ex.Message }),
            ConflictException ex => (HttpStatusCode.Conflict, new { message = ex.Message }),
            PostgresException ex when ex.SqlState == PostgresErrorCodes.UniqueViolation =>
                (HttpStatusCode.Conflict, new { message = "Já existe um registro com os mesmos dados." }),
            PostgresException ex when ex.SqlState == PostgresErrorCodes.ForeignKeyViolation =>
                (HttpStatusCode.Conflict, new { message = "O registro possui vínculos e não pode ser removido." }),
            PostgresException ex when ex.SqlState is PostgresErrorCodes.CheckViolation or PostgresErrorCodes.NotNullViolation =>
                (HttpStatusCode.BadRequest, new { message = "Os dados enviados são inválidos." }),
            _ => (HttpStatusCode.InternalServerError, new { message = "Ocorreu um erro interno no servidor." })
        };

        if ((int)status >= 500) logger.LogError(exception, "Erro não tratado na API");
        context.Response.StatusCode = (int)status;
        await context.Response.WriteAsJsonAsync(body);
    }
}
