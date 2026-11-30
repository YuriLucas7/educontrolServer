using EduControl.Server.Models;
using EduControl.Server.Services;

namespace EduControl.Server.Controllers;

public static class SolicitacaoSuporteController
{
    public static IEndpointRouteBuilder MapSolicitacaoSuporteEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/support-requests")
            .WithTags("Suporte")
            .RequireAuthorization();

        group.MapGet("/", async (HttpContext context, SolicitacaoSuporteService service, CancellationToken ct) =>
            Results.Ok(await service.Listar(new CurrentUser(context.User), ct)));

        group.MapPost("/", async (SolicitacaoSuporteRequisicao request, HttpContext context, SolicitacaoSuporteService service, CancellationToken ct) =>
        {
            var id = await service.Criar(request, new CurrentUser(context.User), ct);

            return Results.Created($"/api/support-requests/{id}", new { id });
        });

        group.MapPut("/{id:guid}/answer", async (Guid id, RespostaSuporteRequisicao request, HttpContext context, SolicitacaoSuporteService service, CancellationToken ct) =>
        {
            await service.Responder(id, request, new CurrentUser(context.User), ct);

            return Results.NoContent();
        });

        group.MapPost("/{id:guid}/close", async (Guid id, HttpContext context, SolicitacaoSuporteService service, CancellationToken ct) =>
        {
            await service.Encerrar(id, new CurrentUser(context.User), ct);

            return Results.NoContent();
        });

        return app;
    }
}
