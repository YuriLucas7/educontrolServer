namespace EduControl.Server.Validations;

public sealed class CsrfProtectionMiddleware(RequestDelegate next)
{
    private static readonly HashSet<string> SafeMethods =
        [HttpMethods.Get, HttpMethods.Head, HttpMethods.Options, HttpMethods.Trace];

    public async Task Invoke(HttpContext context)
    {
        var isApiRequest = context.Request.Path.StartsWithSegments("/api");
        var isLogin = context.Request.Path.Equals("/api/auth/login", StringComparison.OrdinalIgnoreCase);

        if (isApiRequest && !isLogin && !SafeMethods.Contains(context.Request.Method) &&
            context.Request.Headers["X-EduControl-CSRF"] != "1")
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new
            {
                message = "A requisição não passou pela verificação de segurança."
            });

            return;
        }

        await next(context);
    }
}
