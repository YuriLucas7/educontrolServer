namespace EduControl.Server.Models;

public class Turma
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public int Ano { get; set; }
    public string Identificador { get; set; } = string.Empty;
    public bool Ativa { get; set; } = true;
}

public record TurmaRequisicao(string Nome, int Ano, string Identificador, bool Ativa = true);
