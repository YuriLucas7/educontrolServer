using EduControl.Server.Models;
using EduControl.Server.Services;

namespace EduControl.Server.Controllers;

public static class AlunoController
{
    public static IEndpointRouteBuilder MapAlunoEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/students").WithTags("Alunos").RequireAuthorization();

        group.MapGet("/", async (HttpContext context, AlunoService service, CancellationToken ct) =>
            Results.Ok(await service.Listar(new CurrentUser(context.User), ct)));

        group.MapGet("/{id:guid}", async (Guid id, HttpContext context, AlunoService service, CancellationToken ct) =>
            Results.Ok(await service.Obter(id, new CurrentUser(context.User), ct)));

        group.MapPost("/", async (AlunoRequisicao request, HttpContext context, AlunoService service, CancellationToken ct) =>
        {
            var id = await service.Criar(request, new CurrentUser(context.User), ct);

            return Results.Created($"/api/students/{id}", new { id });
        });

        group.MapPut("/{id:guid}", async (Guid id, AlunoRequisicao request, HttpContext context, AlunoService service, CancellationToken ct) =>
        {
            await service.Atualizar(id, request, new CurrentUser(context.User), ct);

            return Results.NoContent();
        });

        group.MapDelete("/{id:guid}", async (Guid id, HttpContext context, AlunoService service, CancellationToken ct) =>
        {
            await service.Excluir(id, new CurrentUser(context.User), ct);

            return Results.NoContent();
        });

        return app;
    }
}
