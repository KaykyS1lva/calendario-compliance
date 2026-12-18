using Calendario.Application.Abstacoes;
using Calendario.Domain.Clientes;
using Calendario.Domain.Common;
using Calendario.Domain.Obrigacoes;
using Calendario.Domain.Pendencias;
using Calendario.Domain.Prazos;
using Calendario.Domain.ValueObjects;

namespace Calendario.Application.Pendencias;

/// <summary>
/// Materializa as pendências de uma competência (M3): para cada cliente
/// ATIVO do escritório × obrigação aplicável ao seu regime, gera a linha
/// com prazo calculado pelo motor (feriados incluídos).
///
/// Idempotente: linhas já existentes (cliente × tipo × competência) são
/// puladas — o job pode rodar quantas vezes quiser.
/// </summary>
public sealed class GerarPendenciasHandler(
    ICurrentTenant tenant,
    IClienteRepository clientes,
    IPendenciaRepository pendencias,
    IFeriados feriados,
    MotorPrazos motor)
{
    public async Task<ResultadoGeracaoPendencias> HandleAsync(
        Competencia competencia, CancellationToken ct = default)
    {
        var todos = await clientes.ListarAsync(ct);
        var ativos = todos.Where(c => c.Ativo).ToList(); // Regra #6: inativo não gera

        var tabelaFeriados = await feriados.ObterAsync(ct);
        var catalogo = TipoObrigacao.CatalogoPadrao;

        var geradas = 0;
        var jaExistentes = 0;
        var clientesAfetados = new HashSet<Guid>();

        foreach (var cliente in ativos)
        {
            foreach (var tipo in catalogo.Where(t => AplicaNestaCompetencia(t, competencia)))
            {
                if (!tipo.AplicaARegime(cliente.Regime))
                    continue;

                if (await pendencias.ExisteAsync(cliente.Id, tipo.Codigo, competencia, ct))
                {
                    jaExistentes++;
                    continue;
                }

                var prazo = motor.Calcular(tipo.RegraPrazo, competencia, tabelaFeriados);
                pendencias.Adicionar(ObrigacaoPendente.Gerar(cliente, tipo, competencia, prazo));
                geradas++;
                clientesAfetados.Add(cliente.Id);
            }
        }

        return new ResultadoGeracaoPendencias(geradas, jaExistentes, clientesAfetados.Count);
    }

    /// <summary>
    /// Obrigações anuais são geradas apenas na competência de janeiro
    /// (convenção: DEFIS/ECD da competência 2026-01 vencem em 2026).
    /// Trimestrais, na primeira competência do trimestre.
    /// </summary>
    private static bool AplicaNestaCompetencia(TipoObrigacao tipo, Competencia competencia) =>
        tipo.Frequencia switch
        {
            Frequencia.Mensal => true,
            Frequencia.Trimestral => competencia.Mes % 3 == 1,
            Frequencia.Anual => competencia.Mes == 1,
            _ => false
        };
}
