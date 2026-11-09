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

public record AtividadeRequisicao(
    string Titulo,
    string Disciplina,
    Guid TurmaId,
    string Periodo,
    bool AvaliacaoObrigatoria,
    DateTime Prazo,
    string? Icone,
    string? Tom);
