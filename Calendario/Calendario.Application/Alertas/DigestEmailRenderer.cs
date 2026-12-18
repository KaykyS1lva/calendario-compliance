using System.Text;
using Calendario.Application.Pendencias;

namespace Calendario.Application.Alertas;

/// <summary>
/// Renderiza o e-mail do digest (função pura — testável sem infra).
/// </summary>
public static class DigestEmailRenderer
{
    public static (string Assunto, string CorpoHtml) Render(DigestAlertaDto digest)
    {
        var assunto = digest.TemConteudo
            ? $"Central de Obrigações — {digest.VencemHoje.Count} vencem hoje, {digest.Atrasadas.Count} atrasada(s)"
            : "Central de Obrigações — nenhuma pendência para os próximos dias";

        var sb = new StringBuilder();
        sb.AppendLine("<h2>Central de Obrigações</h2>");
        sb.AppendLine($"<p>Olá, equipe <strong>{Escape(digest.EscritorioNome)}</strong>! Resumo de hoje:</p>");

        sb.AppendLine("<ul>");
        sb.AppendLine($"<li><strong>{digest.VencemHoje.Count}</strong> obrigação(ões) vencem <strong>hoje</strong></li>");
        sb.AppendLine($"<li><strong>{digest.VencemNosProximosDias.Count}</strong> vencem nos próximos {digest.DiasAntecipacao} dias</li>");
        sb.AppendLine($"<li><strong style=\"color:#dc3545\">{digest.Atrasadas.Count}</strong> atrasada(s)</li>");
        sb.AppendLine("</ul>");

        Secao(sb, "Vencem hoje", digest.VencemHoje, "#dc3545");
        Secao(sb, $"Próximos {digest.DiasAntecipacao} dias", digest.VencemNosProximosDias, "#fd7e14");
        Secao(sb, "Atrasadas", digest.Atrasadas, "#dc3545");

        sb.AppendLine("<p style=\"color:#6c757d;font-size:12px\">E-mail automático do Calendário de Compliance. Não responda.</p>");
        return (assunto, sb.ToString());
    }

    private static void Secao(StringBuilder sb, string titulo, IReadOnlyList<PendenciaDto> pendencias, string cor)
    {
        if (pendencias.Count == 0)
            return;

        sb.AppendLine($"<h3 style=\"color:{cor}\">{titulo}</h3>");
        sb.AppendLine("<table border=\"1\" cellpadding=\"6\" cellspacing=\"0\" style=\"border-collapse:collapse\">");
        sb.AppendLine("<tr><th>Cliente</th><th>Obrigação</th><th>Competência</th><th>Prazo</th></tr>");
        foreach (var p in pendencias)
        {
            sb.AppendLine(
                $"<tr><td>{Escape(p.ClienteRazaoSocial)}</td><td>{Escape(p.TipoCodigo)}</td>" +
                $"<td>{p.Competencia}</td><td>{p.Prazo:dd/MM/yyyy}</td></tr>");
        }
        sb.AppendLine("</table>");
    }

    private static string Escape(string texto) =>
        texto.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}
