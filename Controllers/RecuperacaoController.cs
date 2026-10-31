using EduControl.Server.Models;
using EduControl.Server.Services;

namespace EduControl.Server.Controllers;

public static class RecuperacaoController
{
    public static IEndpointRouteBuilder MapRecuperacaoEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/recoveries").WithTags("Recuperações").RequireAuthorization();

        group.MapGet("/", async (HttpContext context, RecuperacaoService service, CancellationToken ct) =>
            Results.Ok(await service.Listar(new CurrentUser(context.User), ct)));

        group.MapPut("/", async (RecuperacaoRequisicao request, HttpContext context, RecuperacaoService service, CancellationToken ct) =>
        {
            var id = await service.Salvar(request, new CurrentUser(context.User), ct);

            return Results.Ok(new { id });
        });

        return app;
    }
}
