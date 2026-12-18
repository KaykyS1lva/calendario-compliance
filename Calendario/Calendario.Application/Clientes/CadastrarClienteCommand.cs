using Calendario.Domain.Common;

namespace Calendario.Application.Clientes;

/// <summary>Comando de cadastro/edição de cliente (input da UI).</summary>
public sealed record CadastrarClienteCommand(string RazaoSocial, string Cnpj, string Regime);
