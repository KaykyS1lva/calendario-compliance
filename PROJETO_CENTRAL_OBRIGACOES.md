# 🗓️ PROJETO: CENTRAL DE OBRIGAÇÕES — CALENDÁRIO DE COMPLIANCE CONTÁBIL

> Especificação completa transferida de outra sessão de mentoria. Este documento
> descreve o produto a ser construído **neste projeto** (`Calendario.slnx`).
> Atue como engenheiro sênior: siga a arquitetura, o modelo de domínio e o plano
> de fatias verticais. Não pule as regras de negócio críticas (seção 6) — são o
> coração do produto.

---

## 1. O Problema em Números

Um escritório contábil pequeno cuida de **30–80 CNPJs**. Cada CNPJ tem
**8–15 obrigações mensais/trimestrais/anuais**. Conta: **~600 prazos por mês**
para uma equipe de 3–6 pessoas. Perder um prazo significa:

- **Multa do cliente** (ex: DCTF em atraso — 2% ao mês, até 20% + juros SELIC)
- **Quebra de confiança** → risco de perder o honorário
- **Retrabalho** → entrega em atraso gera retificações

Hoje isso é gerenciado em **planilha de Excel** (ou na cabeça do dono).
A planilha não notifica, não calcula prazo por regime, não tem histórico.

> **Tese do produto:** substituir a planilha por algo que **calcula prazos,
> alerta antes e prova a entrega**.

---

## 2. Personas

| Persona | O que faz no sistema | Dor |
|---|---|---|
| **Contador (dono)** | Configura escritório, cadastra clientes, supervisiona, fatura | "Será que meu estagiário entregou o DAS daquele cliente?" |
| **Estagiário/auxiliar** | Marca entregas, anexa comprovantes, vê "meu dia" | "Quais obrigações vencem essa semana?" |
| **Cliente (opcional, fase 2)** | Só visualiza status das suas obrigações | "Minha contabilidade está em dia?" |

---

## 3. Escopo Funcional

### MVP (versão 1)

**M1. Gestão de escritório e clientes**
- Cadastro multi-tenant (um escritório = um tenant)
- Cadastro de CNPJ: razão social, regime tributário (Simples / Presumido /
  Real), CNAE, tipo de atividade
- **Importação em massa via CSV** (o escritório já tem os dados na planilha —
  a importação é a feature que faz ele migrar)

**M2. Catálogo de obrigações (o coração do sistema)**
Tipos pré-cadastrados com **regra de prazo parametrizada**:

| Obrigação | Frequência | Regra de prazo (exemplo) | Aplica a |
|---|---|---|---|
| PGDAS-D | Mensal | dia 20 do mês seguinte | Simples |
| DAS | Mensal | dia 20 do mês seguinte | Simples |
| DCTF | Mensal | dia 25 do mês seguinte | Presumido/Real |
| DEFIS | Anual | 31/03 | Simples |
| ECD (Livro Caixa Digital) | Anual | último dia útil de maio | Todos |
| EFD ICMS/IPI | Mensal | dia 15 do mês seguinte | Indústrias/comércio |
| DARF 2089 (IRPJ) | Mensal | último dia útil do mês | Lucro Presumido |

- **Motor de prazos** considera: dias úteis, feriados nacionais (tabela
  editável), regime do cliente, exceções por portaria

**M3. Pipeline de entregas**
- Job mensal **materializa** as pendências (cliente × mês × obrigação)
- Status: `Pendente → Em andamento → Entregue` (+ `Atrasada`, **derivado**,
  não armazenado)
- Marcação de entrega **com comprovante obrigatório** (upload do DARF/recibo)
- Trilha de auditoria: quem marcou, quando, o que anexou

**M4. Alertas**
- Configuração por escritório: "alertar X dias antes"
- Canais: e-mail (MVP) → WhatsApp (fase 2)
- Digest diário: "Hoje vencem 3. Esta semana, 12. Atrasadas: 1."

### Fase 2 (após validação do MVP)
- Painel de honorários (obrigações entregues × contrato por cliente)
- Acesso do cliente final (leitura)
- White-label (logo e cores do escritório)
- API pública para integrar com o ERP do escritório

### Fora de escopo (decisão consciente)
- ❌ Emissão/transmissão das obrigações (domínio de ERP/SEFAZ — aqui gerencia
  o **fluxo**, não executa a entrega)
- ❌ Contabilidade em si (lançamentos, balancete)

---

## 4. Modelo de Domínio

```csharp
// Entidades principais (simplificado)

public class Escritorio                    // tenant root
{
    public Guid Id { get; }
    public string Nome { get; private set; }
    public ConfigAlerta ConfigAlerta { get; private set; }  // dias de antecipação
}

public class ClienteEmpresa                 // agregado por escritório
{
    public Guid Id { get; }
    public string RazaoSocial { get; private set; }
    public Cnpj Cnpj { get; }                // Value Object (valida dígitos)
    public RegimeTributario Regime { get; private set; }  // enum
    public bool Ativo { get; private set; }
}

public class TipoObrigacao                  // catálogo (seed + editável)
{
    public string Codigo { get; }            // "PGDAS-D", "DCTF"...
    public string Nome { get; }
    public Frequencia Frequencia { get; }    // Mensal | Trimestral | Anual
    public RegraPrazo RegraPrazo { get; }    // VO: dia base + offset + dias úteis
    public RegimeTributario[] AplicaA { get; }
}

public class ObrigacaoPendente              // gerada pelo job mensal ("linha da planilha")
{
    public Guid Id { get; }
    public Guid ClienteId { get; }
    public string TipoCodigo { get; }
    public Competencia Competencia { get; }  // VO: (ano, mes)
    public DateTime Prazo { get; private set; }   // calculado pelo motor
    public StatusEntrega Status { get; private set; }
    public Entrega? Entrega { get; private set; }
}

public class Entrega                        // só existe se houve entrega
{
    public Guid ResponsavelId { get; }       // auditoria: quem marcou
    public DateTime EntregueEm { get; }
    public Comprovante Comprovante { get; }  // arquivo + hash SHA-256
}
```

**Decisões de domínio importantes:**
- `Atrasada` **não é status armazenado** — é derivado
  (`Prazo < hoje && Status != Entregue`). Status manual mentindo é bug clássico.
- `Competencia` como Value Object evita bugs de "mês 13".
- O job mensal **materializa** as pendências (gera as linhas) em vez de calcular
  on-the-fly. Motivo: histórico, performance e auditoria.

---

## 5. Arquitetura

```
                    ┌─────────────────────────────┐
   Browser ────────▶│  Web (ASP.NET Core MVC /   │
                    │  Razor Pages ou Blazor)     │
                    └─────────────┬───────────────┘
                                  │
                    ┌─────────────▼───────────────┐
                    │  Application Layer          │
                    │  (Use Cases: MarcarEntrega, │
                    │   GerarPendenciasDoMes, ...)│
                    └─────────────┬───────────────┘
                         ┌────────┴────────┐
              ┌──────────▼───┐     ┌────────▼─────────┐
              │ Domain Model │     │ Infrastructure    │
              │ (puro, sem   │     │ EF Core + Postgres│
              │  framework)  │     │ Quartz.NET (jobs) │
              └──────────────┘     │ SMTP e-mail       │
                                   │ File storage      │
                                   └───────────────────┘
```

**Stack:**

| Camada | Tecnologia | Por quê |
|---|---|---|
| Web | ASP.NET Core (Razor Pages) | UI interna não precisa de React — simplicidade vence |
| Domínio | C# puro (sem dependências) | Clean Architecture |
| Dados | EF Core + **Postgres** (ou SQLite no MVP) | multi-tenant + JSONB depois |
| Jobs | Quartz.NET ou `BackgroundService` + cron | geração mensal + digest diário |
| Validação | FluentValidation | validações de negócio explícitas |
| Logs | Serilog (estruturado) | observabilidade desde o dia 1 |
| Auth | ASP.NET Identity + cookies/JWT | RBAC desde o início |
| Testes | xUnit + FluentAssertions | domínio 100% testável (é puro) |

**Multi-tenant:** filtro global no EF Core (`EscritorioId` em toda query,
resolvido do usuário logado). **Nenhuma query esquece o filtro** — decisão de
segurança, não de conveniência.

---

## 6. Regras de Negócio Críticas

1. **Cálculo de prazo:** `RegraPrazo` = (dia base, offset em meses, considera
   dias úteis, tabela de feriados). Ex: "dia 20 do mês seguinte, se cair em
   não-útil, antecipa para o dia útil anterior".
2. **Prorrogações por portaria:** exceções datadas (vigência: "DCTF de 03/2026
   → prazo 31/03 por portaria X"). Sem isso, perde-se a confiança do contador.
3. **Status `Atrasada` derivado** (não armazenado).
4. **Entrega exige comprovante** — invariante do agregado: não existe
   `Entregue` sem `Entrega`.
5. **Reabertura de entrega** só pelo dono do escritório + evento de auditoria.
6. **Cliente inativo não gera pendências** — mas mantém histórico.

---

## 7. Telas (MVP = 6 telas)

1. **Login** (e criação do escritório no primeiro acesso)
2. **Dashboard** — 4 números: *hoje / esta semana / atrasadas / entregues no mês*
3. **Clientes** — lista + cadastro + importação CSV
4. **Pendências** — tabela filtrável (cliente, status, competência)
5. **Detalhe da pendência** — prazo, histórico, marcar entrega com comprovante
6. **Configurações** — catálogo, feriados, alertas, usuários e papéis

---

## 8. Plano de Execução — Fatias Verticais (6 semanas)

| Semana | Fatia | Entregável |
|---|---|---|
| 1 | Setup + domínio puro (`ClienteEmpresa`, `TipoObrigacao`, `RegraPrazo`) + **testes do motor de prazos** | Motor de prazo 100% coberto nas regras |
| 2 | Cadastro de escritório/clientes + importação CSV + auth básica | "Consigo cadastrar meus 40 clientes" |
| 3 | Job de geração de pendências + tela de pendências | "Vejo a planilha turbinada com prazos calculados" |
| 4 | Marcar entrega + comprovante + trilha de auditoria | "Provo o que foi entregue e por quem" |
| 5 | Dashboard + alertas por e-mail (digest diário) | "O sistema me avisa antes" |
| 6 | Feriados/prorrogações + polimento + deploy (Docker) | MVP completo para testar com escritório real |

**Depois:** rodar 1 mês com um escritório real → coletar feedback → fase 2.

---

## 9. Modelo de Negócio (se monetizar)

- **Por cliente gerenciado:** R$ 2–5/mês por CNPJ (50 clientes = R$ 100–250/mês)
- **White-label** (fase 2): o escritório revende com a marca dele
- Começar **grátis para 1 escritório** em troca de feedback semanais

---

## 10. Contexto deste Repositório

- Solution existente: `Calendario.slnx` (projeto `Calendario` já criado).
- Organizar conforme a arquitetura da seção 5 (Domain puro separado da
  infraestrutura). Se a estrutura atual não permitir, criar os projetos:
  `Calendario.Domain`, `Calendario.Application`, `Calendario.Infrastructure`,
  `Calendario.Web`.
- Começar pela **Semana 1**: domínio puro + motor de prazos com testes.
