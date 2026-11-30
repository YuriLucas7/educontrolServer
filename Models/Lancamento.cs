namespace EduControl.Server.Models;

public class Lancamento
{
    public Guid Id { get; set; }
    public Guid AlunoId { get; set; }
    public string Aluno { get; set; } = string.Empty;
    public Guid? AtividadeId { get; set; }
    public string Atividade { get; set; } = string.Empty;
    public Guid TurmaId { get; set; }
    public string Turma { get; set; } = string.Empty;
    public string Disciplina { get; set; } = string.Empty;
    public string Periodo { get; set; } = string.Empty;
    public decimal? Nota { get; set; }
    public int Faltas { get; set; }
    public TipoLancamento Tipo { get; set; }
    public DateOnly? DataAula { get; set; }
    public StatusLancamento Status { get; set; }
    public DateTimeOffset? EnviadoEm { get; set; }
    public string? Justificativa { get; set; }
    public string? JustificativaReabertura { get; set; }
    public string? RevisadoPor { get; set; }
    public DateTimeOffset? RevisadoEm { get; set; }
    public Guid CriadoPor { get; set; }
}

public record LancamentoRequisicao(
    Guid AlunoId,
    Guid? AtividadeId,
    Guid? TurmaId,
    string? Disciplina,
    string? Periodo,
    decimal? Nota,
    int Faltas,
    TipoLancamento Tipo,
    DateOnly? DataAula,
    StatusLancamento Status);

public record JustificativaRequisicao(string Justificativa);
