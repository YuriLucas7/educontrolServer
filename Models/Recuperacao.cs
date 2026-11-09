namespace EduControl.Server.Models;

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

public record RecuperacaoRequisicao(
    Guid AlunoId,
    Guid TurmaId,
    string Disciplina,
    string Periodo,
    decimal Nota);
