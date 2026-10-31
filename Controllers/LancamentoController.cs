using EduControl.Server.Models;
using EduControl.Server.Services;

namespace EduControl.Server.Controllers;

public static class LancamentoController
{
    public static IEndpointRouteBuilder MapLancamentoEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/grade-entries").WithTags("Notas e faltas").RequireAuthorization();

        group.MapGet("/", async (HttpContext context, LancamentoService service, CancellationToken ct) =>
            Results.Ok(await service.Listar(new CurrentUser(context.User), ct)));

        group.MapGet("/{id:guid}", async (Guid id, HttpContext context, LancamentoService service, CancellationToken ct) =>
            Results.Ok(await service.Obter(id, new CurrentUser(context.User), ct)));

        group.MapPost("/", async (LancamentoRequisicao request, HttpContext context, LancamentoService service, CancellationToken ct) =>
        {
            var id = await service.Criar(request, new CurrentUser(context.User), ct);

            return Results.Created($"/api/grade-entries/{id}", new { id });
        });

        group.MapPut("/{id:guid}", async (Guid id, LancamentoRequisicao request, HttpContext context, LancamentoService service, CancellationToken ct) =>
        {
            await service.Atualizar(id, request, new CurrentUser(context.User), ct);

            return Results.NoContent();
        });

        group.MapPost("/{id:guid}/submit", async (Guid id, HttpContext context, LancamentoService service, CancellationToken ct) =>
        {
            await service.Enviar(id, new CurrentUser(context.User), ct);

            return Results.NoContent();
        });

        group.MapPost("/{id:guid}/approve", async (Guid id, HttpContext context, LancamentoService service, CancellationToken ct) =>
        {
            await service.Aprovar(id, new CurrentUser(context.User), ct);

            return Results.NoContent();
        });

        group.MapPost("/{id:guid}/return", async (Guid id, JustificativaRequisicao request, HttpContext context, LancamentoService service, CancellationToken ct) =>
        {
            await service.Devolver(id, request.Justificativa, new CurrentUser(context.User), ct);

            return Results.NoContent();
        });

        group.MapPost("/{id:guid}/reopen", async (Guid id, JustificativaRequisicao request, HttpContext context, LancamentoService service, CancellationToken ct) =>
        {
            await service.Reabrir(id, request.Justificativa, new CurrentUser(context.User), ct);

            return Results.NoContent();
        });

        group.MapDelete("/{id:guid}", async (Guid id, HttpContext context, LancamentoService service, CancellationToken ct) =>
        {
            await service.Excluir(id, new CurrentUser(context.User), ct);

            return Results.NoContent();
        });

        return app;
    }
}
