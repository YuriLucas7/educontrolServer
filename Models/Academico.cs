namespace EduControl.Server.Models;

public class Atividade
{
    public Guid Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Disciplina { get; set; } = string.Empty;
    public Guid TurmaId { get; set; }
    public string Turma { get; set; } = string.Empty;
    public string Periodo { get; set; } = string.Empty;
    public bool AvaliacaoObrigatoria { get; set; }
    public DateTime Prazo { get; set; }
    public StatusAtividade Status { get; set; }
    public string Icone { get; set; } = "✳";
    public string Tom { get; set; } = "lavender";
    public Guid CriadaPor { get; set; }
}

public class Lancamento
{
    public Guid Id { get; set; }
    public Guid AlunoId { get; set; }
    public string Aluno { get; set; } = string.Empty;
    public Guid AtividadeId { get; set; }
    public string Atividade { get; set; } = string.Empty;
    public Guid TurmaId { get; set; }
    public string Turma { get; set; } = string.Empty;
    public string Disciplina { get; set; } = string.Empty;
    public string Periodo { get; set; } = string.Empty;
    public decimal Nota { get; set; }
    public int Faltas { get; set; }
    public StatusLancamento Status { get; set; }
    public DateTimeOffset? EnviadoEm { get; set; }
    public string? Justificativa { get; set; }
    public string? JustificativaReabertura { get; set; }
    public string? RevisadoPor { get; set; }
    public DateTimeOffset? RevisadoEm { get; set; }
    public Guid CriadoPor { get; set; }
}

public class Recuperacao
{
    public Guid Id { get; set; }
    public Guid AlunoId { get; set; }
    public Guid TurmaId { get; set; }
    public string Disciplina { get; set; } = string.Empty;
    public string Periodo { get; set; } = string.Empty;
    public decimal Nota { get; set; }
    public DateTimeOffset RegistradaEm { get; set; }
}

public record AtividadeRequisicao(
    string Titulo,
    string Disciplina,
    Guid TurmaId,
    string Periodo,
    bool AvaliacaoObrigatoria,
    DateTime Prazo,
    string? Icone,
    string? Tom);

public record LancamentoRequisicao(
    Guid AlunoId,
    Guid AtividadeId,
    decimal Nota,
    int Faltas,
    StatusLancamento Status);

public record JustificativaRequisicao(string Justificativa);

public record RecuperacaoRequisicao(
    Guid AlunoId,
    Guid TurmaId,
    string Disciplina,
    string Periodo,
    decimal Nota);
