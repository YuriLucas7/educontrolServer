using EduControl.Server.Repositories;
using EduControl.Server.Services;

namespace EduControl.Server.Controllers;

public static class NotificacaoController
{
    public static IEndpointRouteBuilder MapNotificacaoEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/notifications").WithTags("Notificações").RequireAuthorization();

        group.MapGet("/", async (HttpContext context, NotificacaoRepository repository, CancellationToken ct) =>
            Results.Ok(await repository.Listar(new CurrentUser(context.User).Id, ct)));

        group.MapPut("/{id:guid}/read", async (Guid id, HttpContext context, NotificacaoRepository repository, CancellationToken ct) =>
        {
            await repository.MarcarLida(new CurrentUser(context.User).Id, id, ct);

            return Results.NoContent();
        });

        group.MapPut("/read-all", async (HttpContext context, NotificacaoRepository repository, CancellationToken ct) =>
        {
            await repository.MarcarTodasLidas(new CurrentUser(context.User).Id, ct);

            return Results.NoContent();
        });

        group.MapDelete("/", async (HttpContext context, NotificacaoRepository repository, CancellationToken ct) =>
        {
            await repository.Limpar(new CurrentUser(context.User).Id, ct);

            return Results.NoContent();
        });

        return app;
    }
}
