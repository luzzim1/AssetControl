using AssetControl.Domain.Common;
using AssetControl.Domain.Exceptions;

namespace AssetControl.Application.Common;

public static class Concurrency
{
    public static void Check(Entity entity, string? version)
    {
        byte[] expected;

        try
        {
            expected = Convert.FromBase64String(version ?? "");
        }
        catch (FormatException)
        {
            throw new BusinessException("Versão do registro inválida.");
        }

        if (expected.Length == 0)
            throw new BusinessException("A versão do registro é obrigatória.");
        if (!entity.Version.SequenceEqual(expected))
            throw new ConflictException("O registro foi alterado. Atualize a página e tente novamente.");
    }
}
