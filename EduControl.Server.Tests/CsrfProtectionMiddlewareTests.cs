using EduControl.Server.Validations;
using Microsoft.AspNetCore.Http;

namespace EduControl.Server.Tests;

public sealed class CsrfProtectionMiddlewareTests
{
    [Fact]
    public async Task RejectsUnsafeApiRequestWithoutSecurityHeader()
    {
        var nextCalled = false;
        var middleware = new CsrfProtectionMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Post;
        context.Request.Path = "/api/auth/logout";
        context.Response.Body = new MemoryStream();

        await middleware.Invoke(context);

        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        Assert.False(nextCalled);
    }

    [Fact]
    public async Task AcceptsUnsafeApiRequestWithSecurityHeader()
    {
        var nextCalled = false;
        var middleware = new CsrfProtectionMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Post;
        context.Request.Path = "/api/auth/logout";
        context.Request.Headers["X-EduControl-CSRF"] = "1";

        await middleware.Invoke(context);

        Assert.True(nextCalled);
    }
}
