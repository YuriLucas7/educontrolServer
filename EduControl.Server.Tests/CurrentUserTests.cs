using System.Security.Claims;
using EduControl.Server.Models;
using EduControl.Server.Services;
using EduControl.Server.Validations;
using Xunit;

namespace EduControl.Server.Tests;

public sealed class CurrentUserTests
{
    [Fact]
    public void DirectorClaims_AreMappedCorrectly()
    {
        var id = Guid.NewGuid();
        var current = Create(id, "Diretora", CargoUsuario.Diretor);

        Assert.Equal(id, current.Id);
        Assert.Equal("Diretora", current.Name);
        Assert.True(current.IsDirector);
        Assert.False(current.IsProfessor);
    }

    [Fact]
    public void ProfessorClaims_AreMappedCorrectly()
    {
        var current = Create(Guid.NewGuid(), "Professora", CargoUsuario.Professor);

        Assert.True(current.IsProfessor);
        Assert.False(current.IsDirector);
    }

    [Fact]
    public void MissingIdentifier_IsRejected()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity());
        var current = new CurrentUser(principal);

        Assert.Throws<UnauthorizedException>(() => current.Id);
    }

    private static CurrentUser Create(Guid id, string name, CargoUsuario role)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, id.ToString()),
            new Claim(ClaimTypes.Name, name),
            new Claim(ClaimTypes.Role, role.ToString())
        ], "Tests");

        return new CurrentUser(new ClaimsPrincipal(identity));
    }
}
