namespace EduControl.Server.Models;

public class Turma
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public int Ano { get; set; }
    public string Identificador { get; set; } = string.Empty;
    public bool Ativa { get; set; } = true;
}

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

public record TurmaRequisicao(string Nome, int Ano, string Identificador, bool Ativa = true);

public record AlunoRequisicao(
    string Nome,
    string Email,
    Guid TurmaId,
    DateOnly? DataNascimento,
    string? Sexo,
    string? Cor);
