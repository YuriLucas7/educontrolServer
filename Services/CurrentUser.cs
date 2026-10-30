using System.Security.Claims;
using EduControl.Server.Models;
using EduControl.Server.Validations;

namespace EduControl.Server.Services;

public sealed class CurrentUser(ClaimsPrincipal principal)
{
    public Guid Id => Guid.TryParse(
        principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? id
        : throw new UnauthorizedException("Sessão inválida.");

    public string Name => principal.FindFirstValue(ClaimTypes.Name) ?? "Usuário";

    public CargoUsuario Role => Enum.TryParse<CargoUsuario>(
        principal.FindFirstValue(ClaimTypes.Role), true, out var role)
        ? role
        : throw new UnauthorizedException("Cargo da sessão inválido.");

    public bool IsDirector => Role == CargoUsuario.Diretor;
    public bool IsProfessor => Role == CargoUsuario.Professor;
}
