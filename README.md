# 📅 Central de Obrigações — Calendário de Compliance Contábil

Sistema web para escritórios contábeis gerenciarem os prazos de obrigações
fiscais de seus clientes (CNPJs). Substitui a planilha de Excel por algo que
**calcula prazos, alerta antes e prova a entrega**.

> Especificação completa: [`PROJETO_CENTRAL_OBRIGACOES.md`](PROJETO_CENTRAL_OBRIGACOES.md)

## Problema

Um escritório contábil pequeno cuida de 30–80 CNPJs, cada um com 8–15
obrigações mensais/trimestrais/anuais — **~600 prazos por mês** para uma
equipe de 3–6 pessoas. Perder um prazo gera multa ao cliente, quebra de
confiança e retrabalho. Hoje isso é gerenciado em planilha, que não notifica,
não calcula prazo por regime e não tem histórico.

## Funcionalidades (MVP implementado)

| Módulo | O que faz |
|---|---|
| **Multi-tenant** | Um escritório = um tenant. Filtro global `EscritorioId` no EF Core em **toda** query de negócio — nenhuma query esquece o filtro (decisão de segurança) |
| **Clientes** | Cadastro de CNPJ (validação módulo 11), regime tributário, CNAE. **Importação em massa via CSV** com erros reportados por linha (nada aborta em bloco) |
| **Catálogo de obrigações** | 7 tipos pré-cadastrados (PGDAS-D, DAS, DCTF, DEFIS, ECD, EFD ICMS/IPI, DARF-2089) com regra de prazo parametrizada e aplicabilidade por regime |
| **Motor de prazos** | Dia base + offset em meses + ajuste para dia útil (antecipa), tabela de feriados editável (36 feriados nacionais 2025–2027 semeados), prorrogações por portaria |
| **Pendências** | Job materializa as linhas (cliente × competência × obrigação) com prazo **congelado na geração** (auditável). Idempotente — pode rodar quantas vezes quiser |
| **Entregas** | Marcação com **comprovante obrigatório** (upload + hash SHA-256). Trilha de auditoria: quem marcou, quando, o que anexou. Reabertura só pelo dono, com motivo |
| **Status** | `Pendente → Em andamento → Entregue`. **"Atrasada" é derivado** (`Prazo < hoje && Status != Entregue`) — nunca armazenado |
| **Dashboard** | Os 4 números: vencem hoje / próximos 7 dias / atrasadas / entregues no mês |
| **Alertas** | Digest diário por e-mail (07:00) para os donos, com janela de antecipação configurável por escritório |
| **Auth** | ASP.NET Identity + cookies, papéis `Dono` e `Auxiliar` |

## Stack

| Camada | Tecnologia |
|---|---|
| Web | ASP.NET Core 10 (Razor Pages), tema escuro (Bootstrap 5.3 dark mode) |
| Domínio | C# puro, sem dependências (Clean Architecture) |
| Dados | EF Core 10 + SQL Server (LocalDB no dev) |
| Jobs | `BackgroundService` (geração de pendências + digest diário) |
| Validação | FluentValidation |
| Testes | xUnit + FluentAssertions (143 testes) |

## Arquitetura

```
Calendario/
├── Calendario.Domain/            # Puro, sem framework
│   ├── Clientes/                 #   ClienteEmpresa (agregado)
│   ├── Escritorios/              #   Escritorio (tenant root)
│   ├── Feriados/                 #   Feriado
│   ├── Obrigacoes/               #   TipoObrigacao (catálogo), Prorrogacao
│   ├── Pendencias/               #   ObrigacaoPendente, Entrega, Comprovante, EventoAuditoria
│   ├── Prazos/                   #   MotorPrazos (o coração)
│   └── ValueObjects/             #   Cnpj, Competencia, RegraPrazo, ConfigAlerta
├── Calendario.Application/       # Use cases + interfaces (repositórios, storage, e-mail)
├── Calendario.Infrastructure/    # EF Core, Identity, jobs, file storage, SMTP
└── Calendario/                   # Razor Pages (Web)
```

**Decisões de domínio:**
- `Atrasada` derivado, não armazenado — status manual mentindo é bug clássico
- `Competencia` como Value Object — mata o bug do "mês 13"
- O job **materializa** as pendências (não calcula on-the-fly) — histórico, performance e auditoria
- Prazo congelado na geração: mesmo que a regra mude depois, o prazo da época fica preservado
- Entrega sem comprovante não existe (invariante do agregado)

## Como rodar

```bash
# Pré-requisitos: .NET 10 SDK, SQL Server LocalDB (padrão no Windows + VS)
cd Calendario
dotnet run --project Calendario
# → http://localhost:5102
```

No primeiro acesso, crie o escritório em **"Criar escritório"** (você será o dono).
Para importar clientes em massa, use o modelo `amostra-clientes.csv` (40 empresas
fictícias com CNPJs válidos) em **Clientes → Importar CSV**.

**Configuração opcional (SMTP para os alertas):** seção `Smtp` no `appsettings.json`:
```json
{ "Smtp": { "Host": "smtp.seuprovedor.com", "Port": 587, "Usuario": "...", "Senha": "...", "Remetente": "alertas@seucontabil.com" } }
```
Sem SMTP configurado, o digest registra aviso no log e **não falha**.

## Testes

```bash
dotnet test Calendario/Calendario.Domain.Tests
dotnet test Calendario/Calendario.Application.Tests
# 143 testes: motor de prazos, domínio, use cases (CSV, geração, entregas, digest)
```

## Roadmap

- [ ] **Feriados/prorrogações editáveis por tela** (hoje: feriados via seed, prorrogações via API)
- [ ] Polimento + deploy com Docker
- [ ] Painel de honorários (obrigações entregues × contrato por cliente)
- [ ] Acesso do cliente final (leitura)
- [ ] WhatsApp como canal de alerta
- [ ] White-label e API pública

## Modelo de negócio

Por cliente gerenciado: R$ 2–5/mês por CNPJ. Começar **grátis para 1 escritório**
em troca de feedback semanais.
