namespace EduControl.Server.Models;

public class Notificacao
{
    public Guid Id { get; set; }
    public string ChaveEvento { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string Mensagem { get; set; } = string.Empty;
    public DateTimeOffset CriadaEm { get; set; }
    public bool Lida { get; set; }
}
