using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Wrexercise.Features.Atividades;
using Wrexercise.Features.Jogo;
using Wrexercise.Features.Notificacoes;
using Wrexercise.Features.Reacoes;

namespace Wrexercise.IntegrationTests;

internal static class TestHostDefaults
{
    /// <summary>
    /// Servidor de teste mais leve: só registra avisos e erros, liga as feature flags e não roda a manutenção periódica.
    /// Os testes que precisam da manutenção chamam a regra diretamente.
    /// </summary>
    public static IWebHostBuilder UseTestDefaults(this IWebHostBuilder builder) =>
        builder
            .UseSetting("Logging:LogLevel:Default", "Warning")
            // As funcionalidades atrás de flag são testadas ligadas; quem testa desligada sobrescreve.
            .UseSetting("FeatureFlags:TodoMundo", "true")
            .ConfigureTestServices(services =>
            {
                var periodicos = services
                    .Where(service =>
                        service.ImplementationType == typeof(EncerramentoRevisoesBackgroundService)
                        || service.ImplementationType == typeof(LimpezaAvataresBackgroundService)
                        || service.ImplementationType == typeof(EnvioPushBackgroundService)
                        || service.ImplementationType == typeof(ExpiracaoTreinosBackgroundService)
                        || service.ImplementationType == typeof(CartasNaoCumpridasBackgroundService)
                        || service.ImplementationType == typeof(AvisoSequenciaBackgroundService))
                    .ToList();
                foreach (var service in periodicos)
                {
                    services.Remove(service);
                }
            });
}
