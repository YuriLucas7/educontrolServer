using EduControl.Server.Models;
using EduControl.Server.Services;

namespace EduControl.Server.Controllers;

public static class AtividadeController
{
    public static IEndpointRouteBuilder MapAtividadeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/activities").WithTags("Atividades").RequireAuthorization();

        group.MapGet("/", async (HttpContext context, AtividadeService service, CancellationToken ct) =>
            Results.Ok(await service.Listar(new CurrentUser(context.User), ct)));

        group.MapGet("/{id:guid}", async (Guid id, HttpContext context, AtividadeService service, CancellationToken ct) =>
            Results.Ok(await service.Obter(id, new CurrentUser(context.User), ct)));

        group.MapPost("/", async (AtividadeRequisicao request, HttpContext context, AtividadeService service, CancellationToken ct) =>
        {
            var id = await service.Criar(request, new CurrentUser(context.User), ct);

            return Results.Created($"/api/activities/{id}", new { id });
        });

        group.MapPut("/{id:guid}", async (Guid id, AtividadeRequisicao request, HttpContext context, AtividadeService service, CancellationToken ct) =>
        {
            await service.Atualizar(id, request, new CurrentUser(context.User), ct);

            return Results.NoContent();
        });

        group.MapPost("/{id:guid}/review/{status}", async (Guid id, StatusAtividade status, HttpContext context, AtividadeService service, CancellationToken ct) =>
        {
            await service.Revisar(id, status, new CurrentUser(context.User), ct);

            return Results.NoContent();
        });

        group.MapDelete("/{id:guid}", async (Guid id, HttpContext context, AtividadeService service, CancellationToken ct) =>
        {
            await service.Excluir(id, new CurrentUser(context.User), ct);

            return Results.NoContent();
        });

        return app;
    }
}
