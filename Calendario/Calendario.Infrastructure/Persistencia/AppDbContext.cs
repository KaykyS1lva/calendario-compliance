using Calendario.Application.Abstacoes;
using Calendario.Domain.Clientes;
using Calendario.Domain.Escritorios;
using Calendario.Domain.Feriados;
using Calendario.Domain.Pendencias;
using Calendario.Domain.ValueObjects;
using Calendario.Infrastructure.Identidade;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Calendario.Infrastructure.Persistencia;

/// <summary>
/// DbContext da aplicação. Decisão de SEGURANÇA (não de conveniência):
/// filtro global por EscritorioId em toda entidade de negócio —
/// nenhuma query esquece o filtro.
/// </summary>
public sealed class AppDbContext(
    DbContextOptions<AppDbContext> options,
    ICurrentTenant tenant) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<ClienteEmpresa> Clientes => Set<ClienteEmpresa>();
    public DbSet<Escritorio> Escritorios => Set<Escritorio>();
    public DbSet<ObrigacaoPendente> Pendencias => Set<ObrigacaoPendente>();
    public DbSet<Entrega> Entregas => Set<Entrega>();
    public DbSet<EventoAuditoria> EventosAuditoria => Set<EventoAuditoria>();
    public DbSet<Feriado> Feriados => Set<Feriado>();

    private Guid TenantId => tenant.EscritorioId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Escritorio>(e =>
        {
            e.ToTable("Escritorios");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nome).HasMaxLength(200).IsRequired();
            e.ComplexProperty(x => x.ConfigAlerta, c =>
            {
                c.Property(p => p.DiasAntecipacao).HasColumnName("AlertaDiasAntecipacao");
            });
        });

        modelBuilder.Entity<ClienteEmpresa>(e =>
        {
            e.ToTable("Clientes");
            e.HasKey(x => x.Id);
            e.Property(x => x.RazaoSocial).HasMaxLength(300).IsRequired();

            // CNPJ como string (14 dígitos) — a validação vive no domínio.
            e.Property(x => x.Cnpj).HasConversion(
                c => c.Numero,
                s => Cnpj.Criar(s))
                .HasMaxLength(14)
                .IsRequired();

            e.Property(x => x.Cnae).HasMaxLength(20);
            e.Property(x => x.Regime).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Ativo);

            // Multi-tenant: shadow property + filtro global. Nenhuma query escapa.
            e.Property<Guid>("EscritorioId");
            e.HasIndex("EscritorioId", nameof(ClienteEmpresa.Cnpj)).IsUnique();
            e.HasQueryFilter(c => EF.Property<Guid>(c, "EscritorioId") == TenantId);
        });

        modelBuilder.Entity<Feriado>(e =>
        {
            e.ToTable("Feriados");
            e.HasKey(x => x.Data);
            e.Property(x => x.Descricao).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<ObrigacaoPendente>(e =>
        {
            e.ToTable("Pendencias");
            e.HasKey(x => x.Id);
            e.Property(x => x.ClienteId);
            e.Property(x => x.TipoCodigo).HasMaxLength(20).IsRequired();
            e.ComplexProperty(x => x.Competencia, c =>
            {
                c.Property(p => p.Ano).HasColumnName("CompetenciaAno");
                c.Property(p => p.Mes).HasColumnName("CompetenciaMes");
            });
            e.Property(x => x.Prazo);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

            // Multi-tenant: mesmo padrão de segurança dos clientes.
            // (Idempotência garantida em aplicação: ExisteAsync + job single-instance;
            // complex properties não participam de índices no EF Core.)
            e.Property<Guid>("EscritorioId");
            e.HasIndex("EscritorioId", nameof(ObrigacaoPendente.ClienteId), nameof(ObrigacaoPendente.TipoCodigo));
            e.HasQueryFilter(p => EF.Property<Guid>(p, "EscritorioId") == TenantId);
        });

        modelBuilder.Entity<Entrega>(e =>
        {
            e.ToTable("Entregas");
            e.HasKey(x => x.Id);
            e.Property(x => x.PendenciaId);
            e.Property(x => x.ResponsavelId);
            e.Property(x => x.ResponsavelNome).HasMaxLength(256).IsRequired();
            e.Property(x => x.EntregueEm);
            e.ComplexProperty(x => x.Comprovante, c =>
            {
                c.Property(p => p.NomeArquivo).HasMaxLength(300).HasColumnName("ComprovanteNomeArquivo");
                c.Property(p => p.TamanhoBytes).HasColumnName("ComprovanteTamanhoBytes");
                c.Property(p => p.HashSha256).HasMaxLength(64).HasColumnName("ComprovanteHashSha256");
                c.Property(p => p.Caminho).HasMaxLength(500).HasColumnName("ComprovanteCaminho");
            });

            // Histórico: entregas antigas (reabertas) permanecem para auditoria.
            e.HasIndex(x => x.PendenciaId);
            e.HasQueryFilter(x => EF.Property<Guid>(x, "EscritorioId") == TenantId);
            e.Property<Guid>("EscritorioId");
        });

        modelBuilder.Entity<EventoAuditoria>(e =>
        {
            e.ToTable("EventosAuditoria");
            e.HasKey(x => x.Id);
            e.Property(x => x.PendenciaId);
            e.Property(x => x.Tipo).HasMaxLength(50).IsRequired();
            e.Property(x => x.ResponsavelId);
            e.Property(x => x.ResponsavelNome).HasMaxLength(256).IsRequired();
            e.Property(x => x.OcorridoEm);
            e.Property(x => x.Detalhes).HasMaxLength(1000).IsRequired();

            e.HasIndex(x => x.PendenciaId);
            e.HasQueryFilter(x => EF.Property<Guid>(x, "EscritorioId") == TenantId);
            e.Property<Guid>("EscritorioId");
        });
    }
}
