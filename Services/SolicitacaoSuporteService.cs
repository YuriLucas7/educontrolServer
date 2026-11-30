using EduControl.Server.Models;
using EduControl.Server.Repositories;
using EduControl.Server.Validations;

namespace EduControl.Server.Services;

public sealed class SolicitacaoSuporteService(
    SolicitacaoSuporteRepository repository,
    NotificacaoRepository notificacoes,
    AuditoriaRepository auditoria) : BaseService
{
    private static readonly HashSet<string> CategoriasValidas =
        ["Acesso e login", "Dados acadêmicos", "Erro no sistema", "Sugestão", "Outro"];

    public Task<List<SolicitacaoSuporte>> Listar(CurrentUser user, CancellationToken cancellationToken = default) =>
        repository.Listar(user.Id, user.IsDirector, cancellationToken);

    public async Task<Guid> Criar(SolicitacaoSuporteRequisicao request, CurrentUser user, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Categoria) || !CategoriasValidas.Contains(request.Categoria))
            AddError(nameof(request.Categoria), "Informe uma categoria válida.");

        if (string.IsNullOrWhiteSpace(request.Motivo) || request.Motivo.Trim().Length is < 4 or > 100)
            AddError(nameof(request.Motivo), "O motivo deve ter entre 4 e 100 caracteres.");

        if (string.IsNullOrWhiteSpace(request.Descricao) || request.Descricao.Trim().Length is < 10 or > 1000)
            AddError(nameof(request.Descricao), "A descrição deve ter entre 10 e 1000 caracteres.");

        ThrowIfInvalid();
        var item = new SolicitacaoSuporte
        {
            Id = Guid.NewGuid(),
            UsuarioId = user.Id,
            Categoria = request.Categoria,
            Motivo = request.Motivo.Trim(),
            Descricao = request.Descricao.Trim()
        };
        await repository.Criar(item, cancellationToken);
        await notificacoes.CriarParaCargo(
            CargoUsuario.Diretor,
            $"support.created:{item.Id}",
            "Nova solicitação de suporte",
            $"{user.Name}: {item.Motivo}",
            cancellationToken);
        await auditoria.Registrar(user.Id, "SolicitacaoSuporte", item.Id, "Criada", new { item.Categoria }, cancellationToken);

        return item.Id;
    }

    public async Task Responder(Guid id, RespostaSuporteRequisicao request, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireDirector(user);

        if (string.IsNullOrWhiteSpace(request.Resposta) || request.Resposta.Trim().Length is < 5 or > 1000)
            AddError(nameof(request.Resposta), "A resposta deve ter entre 5 e 1000 caracteres.");

        ThrowIfInvalid();
        var requesterId = await repository.Responder(id, user.Id, request.Resposta.Trim(), cancellationToken)
            ?? throw new ConflictException("A solicitação não existe ou já foi encerrada.");
        await notificacoes.Criar(
            requesterId,
            $"support.answered:{id}:{DateTimeOffset.UtcNow:O}",
            "Solicitação de suporte respondida",
            "A Direção respondeu à sua solicitação de suporte.",
            cancellationToken);
        await auditoria.Registrar(user.Id, "SolicitacaoSuporte", id, "Respondida", cancellationToken: cancellationToken);
    }

    public async Task Encerrar(Guid id, CurrentUser user, CancellationToken cancellationToken = default)
    {
        AccessService.RequireDirector(user);
        var requesterId = await repository.Encerrar(id, user.Id, cancellationToken)
            ?? throw new ConflictException("A solicitação não existe ou já foi encerrada.");
        await notificacoes.Criar(
            requesterId,
            $"support.closed:{id}",
            "Solicitação de suporte encerrada",
            "Sua solicitação de suporte foi encerrada.",
            cancellationToken);
        await auditoria.Registrar(user.Id, "SolicitacaoSuporte", id, "Encerrada", cancellationToken: cancellationToken);
    }
}
