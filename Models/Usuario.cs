namespace EduControl.Server.Models;

public class Usuario
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public string SenhaHash { get; set; } = string.Empty;
    public CargoUsuario Cargo { get; set; }
    public string? Sexo { get; set; }
    public DateOnly? DataNascimento { get; set; }
    public bool Ativo { get; set; } = true;
    public DateTimeOffset CriadoEm { get; set; }
}

public record UsuarioResposta(
    Guid Id,
    string Email,
    string Name,
    string Role,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<string> Classes,
    string? Sex,
    DateOnly? BirthDate,
    bool Active);

public record LoginRequisicao(string Email, string Password);

public record UsuarioCriacaoRequisicao(
    string Email,
    string Nome,
    string Senha,
    CargoUsuario Cargo,
    IReadOnlyList<Guid>? TurmaIds);

public record UsuarioAtualizacaoRequisicao(
    string Nome,
    CargoUsuario Cargo,
    bool Ativo,
    IReadOnlyList<Guid>? TurmaIds);

public record PerfilAtualizacaoRequisicao(
    string Nome,
    string? Sexo,
    DateOnly? DataNascimento);

public record SenhaAtualizacaoRequisicao(
    string SenhaAtual,
    string NovaSenha);
