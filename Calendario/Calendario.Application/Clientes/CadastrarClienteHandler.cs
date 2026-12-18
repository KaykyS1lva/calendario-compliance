using Calendario.Application.Abstacoes;
using Calendario.Domain.Clientes;
using Calendario.Domain.Common;
using FluentValidation;

namespace Calendario.Application.Clientes;

/// <summary>
/// Cadastra um cliente no escritório do usuário logado.
/// Regra: CNPJ duplicado no mesmo escritório → erro amigável.
/// </summary>
public sealed class CadastrarClienteHandler(
    ICurrentTenant tenant,
    IClienteRepository clientes,
    IUnitOfWork uow)
{
    public async Task<Guid> HandleAsync(CadastrarClienteCommand command, CancellationToken ct = default)
    {
        new CadastrarClienteValidator().ValidateAndThrow(command);

        var existente = await clientes.ObterPorCnpjAsync(
            new string(command.Cnpj.Where(char.IsDigit).ToArray()), ct);
        if (existente is not null)
            throw new DomainException($"Já existe um cliente com o CNPJ {command.Cnpj} neste escritório.");

        var regime = RegimeParser.TryParse(command.Regime, out var r)
            ? r
            : throw new DomainException($"Regime tributário inválido: '{command.Regime}'.");

        var cliente = ClienteEmpresa.Criar(command.RazaoSocial, command.Cnpj, regime);
        clientes.Adicionar(cliente);
        await uow.SaveChangesAsync(ct);
        return cliente.Id;
    }
}

public sealed class CadastrarClienteValidator : AbstractValidator<CadastrarClienteCommand>
{
    public CadastrarClienteValidator()
    {
        RuleFor(c => c.RazaoSocial).NotEmpty().WithMessage("Razão social é obrigatória.");
        RuleFor(c => c.Cnpj).NotEmpty().WithMessage("CNPJ é obrigatório.");
        RuleFor(c => c.Regime).NotEmpty().WithMessage("Regime tributário é obrigatório.");
    }
}
