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
        AtividadeId = reader.IsDBNull(3) ? null : reader.GetGuid(3),
        Atividade = reader.GetString(4),
        TurmaId = reader.GetGuid(5),
        Turma = reader.GetString(6),
        Disciplina = reader.GetString(7),
        Periodo = reader.GetString(8),
        Nota = reader.IsDBNull(9) ? null : reader.GetDecimal(9),
        Faltas = reader.GetInt32(10),
        Tipo = Enum.Parse<TipoLancamento>(reader.GetString(11)),
        DataAula = reader.IsDBNull(12) ? null : reader.GetFieldValue<DateOnly>(12),
        Status = Enum.Parse<StatusLancamento>(reader.GetString(13)),
        EnviadoEm = reader.IsDBNull(14) ? null : reader.GetFieldValue<DateTimeOffset>(14),
        Justificativa = reader.IsDBNull(15) ? null : reader.GetString(15),
        JustificativaReabertura = reader.IsDBNull(16) ? null : reader.GetString(16),
        RevisadoPor = reader.IsDBNull(17) ? null : reader.GetString(17),
        RevisadoEm = reader.IsDBNull(18) ? null : reader.GetFieldValue<DateTimeOffset>(18),
        CriadoPor = reader.GetGuid(19)
    };
}
