using EduControl.Server.Models;
using Npgsql;

namespace EduControl.Server.Repositories;

internal static class LancamentoMapper
{
    public static Lancamento Map(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0),
        AlunoId = reader.GetGuid(1),
        Aluno = reader.GetString(2),
        AtividadeId = reader.GetGuid(3),
        Atividade = reader.GetString(4),
        TurmaId = reader.GetGuid(5),
        Turma = reader.GetString(6),
        Disciplina = reader.GetString(7),
        Periodo = reader.GetString(8),
        Nota = reader.GetDecimal(9),
        Faltas = reader.GetInt32(10),
        Status = Enum.Parse<StatusLancamento>(reader.GetString(11)),
        EnviadoEm = reader.IsDBNull(12) ? null : reader.GetFieldValue<DateTimeOffset>(12),
        Justificativa = reader.IsDBNull(13) ? null : reader.GetString(13),
        JustificativaReabertura = reader.IsDBNull(14) ? null : reader.GetString(14),
        RevisadoPor = reader.IsDBNull(15) ? null : reader.GetString(15),
        RevisadoEm = reader.IsDBNull(16) ? null : reader.GetFieldValue<DateTimeOffset>(16),
        CriadoPor = reader.GetGuid(17)
    };
}
