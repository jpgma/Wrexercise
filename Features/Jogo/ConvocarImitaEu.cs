using System.Globalization;
using Npgsql;
using Wrexercise.Infrastructure.Authentication;
using Wrexercise.Infrastructure.Errors;
using Wrexercise.Infrastructure.FeatureFlags;
using Wrexercise.Infrastructure.Files;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.Features.Jogo;

/// <summary>
/// Joga o IMITA EU! (decisão 0094): multipart com <c>cartaId</c>, a foto da pose do anfitrião (<c>arquivo</c>),
/// tirada com a câmera do aplicativo (<c>origemDataCaptura=Camera</c>), e a <c>miniatura</c> JPEG. O resto é o
/// mesmo da Convocação do TODO MUNDO, sem tipo de treino.
/// </summary>
internal static class ConvocarImitaEu
{
    public static async Task<IResult> HandleAsync(
        Guid grupoId,
        HttpContext context,
        NpgsqlDataSource dataSource,
        ArmazenamentoEvidencias armazenamento,
        CancellationToken cancellationToken)
    {
        if (!context.Request.HasFormContentType)
        {
            return ErrosJogo.DadosInvalidos();
        }

        var form = await context.Request.ReadFormAsync(cancellationToken);
        var arquivo = form.Files.GetFile("arquivo");
        var miniatura = form.Files.GetFile("miniatura");
        if (!Guid.TryParse(form["cartaId"].ToString(), out var cartaId) || arquivo is not { Length: > 0 })
        {
            return ErrosJogo.DadosInvalidos();
        }

        // A referência é uma pose de verdade, agora: só a câmera do aplicativo, como a foto de quem imita.
        if (form["origemDataCaptura"].ToString() != "Camera")
        {
            return ErrosJogo.PoseSemCamera();
        }

        DateTimeOffset? capturadaEm = DateTimeOffset.TryParse(
            form["capturadaEm"].ToString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var em)
            ? em
            : null;

        var salvos = new List<string>();
        try
        {
            EvidenciaSalva foto;
            await using (var stream = arquivo.OpenReadStream())
            {
                foto = await armazenamento.SalvarAsync(
                    stream, aceitaVideo: false, ValidacaoMidiaEvidencia.MaxBytes, cancellationToken);
            }

            salvos.Add(foto.CaminhoRelativo);

            // O navegador sempre manda JPEG (prepararEvidencia), e a leitura serve a referência como JPEG.
            if (foto.TipoMime != ValidacaoMidiaEvidencia.TipoMimeMiniatura)
            {
                throw new EvidenciaInvalidaException("A referência precisa ser JPEG.");
            }

            string? caminhoMiniatura = null;
            if (miniatura is { Length: > 0 })
            {
                EvidenciaSalva salva;
                await using (var stream = miniatura.OpenReadStream())
                {
                    salva = await armazenamento.SalvarAsync(
                        stream, aceitaVideo: false, ValidacaoMidiaEvidencia.MaxBytesMiniatura, cancellationToken);
                }

                salvos.Add(salva.CaminhoRelativo);
                if (salva.TipoMime != ValidacaoMidiaEvidencia.TipoMimeMiniatura)
                {
                    throw new EvidenciaInvalidaException("Miniatura precisa ser JPEG.");
                }

                caminhoMiniatura = salva.CaminhoRelativo;
            }

            var (resposta, erro) = await Convocar.CriarAsync(
                dataSource,
                FeatureFlagsOptions.From(context),
                grupoId,
                context.GetSessaoAtual().UsuarioId,
                cartaId,
                CodigoCarta.ImitaEu,
                null,
                new Convocar.ReferenciaPose(foto.CaminhoRelativo, caminhoMiniatura, capturadaEm),
                cancellationToken);
            if (erro is not null)
            {
                ExcluirSalvos(armazenamento, salvos);
                return erro;
            }

            return Results.Json(
                resposta!,
                AppJsonContext.Default.ConvocacaoResponse,
                statusCode: StatusCodes.Status201Created);
        }
        catch (EvidenciaInvalidaException)
        {
            ExcluirSalvos(armazenamento, salvos);
            return ApiProblem.Create(
                StatusCodes.Status400BadRequest,
                "MIDIA_INVALIDA",
                "Verifique a foto enviada.");
        }
        catch
        {
            ExcluirSalvos(armazenamento, salvos);
            throw;
        }
    }

    private static void ExcluirSalvos(ArmazenamentoEvidencias armazenamento, List<string> salvos)
    {
        foreach (var caminho in salvos)
        {
            armazenamento.ExcluirSeExistir(caminho);
        }
    }
}
