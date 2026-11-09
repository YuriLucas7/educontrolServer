using EduControl.Server.Models;
using EduControl.Server.Services;

namespace EduControl.Server.Controllers;

public static class TurmaController
{
    public static IEndpointRouteBuilder MapTurmaEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/classes").WithTags("Turmas").RequireAuthorization();

        group.MapGet("/", async (HttpContext context, TurmaService service, CancellationToken ct) =>
            Results.Ok(await service.Listar(new CurrentUser(context.User), ct)));

        group.MapGet("/{id:guid}", async (Guid id, HttpContext context, TurmaService service, CancellationToken ct) =>
            Results.Ok(await service.Obter(id, new CurrentUser(context.User), ct)));

        group.MapPost("/", async (TurmaRequisicao request, HttpContext context, TurmaService service, CancellationToken ct) =>
        {
            var user = new CurrentUser(context.User);

            AccessService.RequireDirector(user);
            var id = await service.Criar(request, user.Id, ct);

            return Results.Created($"/api/classes/{id}", new { id });
        });

        group.MapPut("/{id:guid}", async (Guid id, TurmaRequisicao request, HttpContext context, TurmaService service, CancellationToken ct) =>
        {
            var user = new CurrentUser(context.User);

            AccessService.RequireDirector(user);
            await service.Atualizar(id, request, user.Id, ct);

            return Results.NoContent();
        });

        group.MapDelete("/{id:guid}", async (Guid id, HttpContext context, TurmaService service, CancellationToken ct) =>
        {
            var user = new CurrentUser(context.User);

            AccessService.RequireDirector(user);
            await service.Excluir(id, user.Id, ct);

            return Results.NoContent();
        });

        return app;
    }
}
