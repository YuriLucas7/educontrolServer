namespace EduControl.Server.Models;

public class SolicitacaoSuporte
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public string Motivo { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Resposta { get; set; }
    public string? RespondidoPor { get; set; }
    public DateTimeOffset CriadaEm { get; set; }
    public DateTimeOffset AtualizadaEm { get; set; }
}

public record SolicitacaoSuporteRequisicao(
    string Categoria,
    string Motivo,
    string Descricao);

public record RespostaSuporteRequisicao(string Resposta);
