namespace EduControl.Server.Models;

public class Aluno
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public Guid TurmaId { get; set; }
    public string Turma { get; set; } = string.Empty;
    public DateOnly? DataNascimento { get; set; }
    public string? Sexo { get; set; }
    public string Cor { get; set; } = "blue";
}

public record AlunoRequisicao(
    string Nome,
    string Email,
    Guid TurmaId,
    DateOnly? DataNascimento,
    string? Sexo,
    string? Cor);
