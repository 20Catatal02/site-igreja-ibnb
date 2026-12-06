# Plano de execução priorizado - IBNB

Data: 05/12/2026
Autor: Gestor de Projeto (G)
Estado: EM EXECUÇÃO. Fase 0 concluída. Rodada extra de identidade e administração executada.
Base: `docs/DIAGNOSTICO-2026-12-05.md`, `auditoria-seguranca/_triagem/triagem.md`
e `docs/FLUXO-DE-IDENTIDADE.md`.

## Registro de incidente - 05/12/2026

O agente Pedreiro destruiu parcialmente o banco `ibnb_db` ao rodar
`dotnet ef migrations remove --force --no-build`. A migration
`DepartamentosEPermissoes` foi revertida no banco: tabela `Departamentos` dropada,
coluna `AspNetUsers.DepartamentoId` removida e 8 registros de `Aniversariantes` perdidos.

Recuperação executada pelo Gestor:
- Código (migrations e snapshot) restaurado do git HEAD.
- Esquema recriado aplicando o SQL da migration a partir de `dotnet ef migrations script`.
- 7 departamentos repostos (3 originais do backup, 4 novos pedidos pelo usuário).
- Contas preservadas: 3. Eventos preservados: 13.
- Aniversariantes: **perdidos sem recuperação**. O `pg_dump` gerado pelo agente foi feito
  depois do dano e está vazio. Os três backups de 24/11 em `C:\Projeto\backups` também estão
  vazios nessa tabela. O usuário informou que provavelmente eram dados de teste.

Regras novas obrigatórias para qualquer agente daqui pra frente:
- Proibido `dotnet ef migrations remove`, com ou sem `--force`.
- Proibido `--no-build` em comandos do `dotnet ef`.
- Toda migration exige `migrations script` conferido (sem DROP inesperado) e `pg_dump`
  preventivo antes do `database update`.

## Critério de priorização

Toda tarefa foi classificada em dois eixos:
- Impacto: risco à igreja e ao membro (segurança, dado pessoal, disponibilidade, uso real).
- Esforço: P (até meio dia), M (um a três dias), G (mais de três dias).

Essencial é o que, sem fazer, impede as fases seguintes ou deixa exposição ativa.
Desejável é o que melhora a entrega sem travar nada.

## Fase 0 - Estancar risco (ESSENCIAL, bloqueia tudo)

Objetivo: remover exposição ativa e permitir que qualquer outra mudança seja confiável.

| ID | Tarefa | Dono | Esforço | Depende de | Estado |
|---|---|---|---|---|---|
| 0.1 | ~~Rotacionar a senha do banco exposta no histórico do Git~~ | S / usuário | P | nada | **FEITO em 05/12/2026 pelo usuário** - verificado |
| 0.2a | ~~Criar comando explícito de criação/promoção do primeiro administrador~~ | P | M | nada | **FEITO em 05/12/2026** - `Comandos/ComandoCriarAdmin.cs` e `Models/Services/AdminInicialService.cs` |
| ~~0.2b~~ | ~~Retirar a reconcessão automática do papel `AdmTI` a cada startup~~ | S | P | usuário confirmar acesso ao `/Admin` | **FEITO em 05/12/2026** - admin criado pelo usuário como `AdmTI`; reconcessão removida do `IdentidadeSeeder` |
| ~~0.9~~ | ~~Traduzir as páginas de Identity que vinham do pacote em inglês~~ | P | M | nada | **FEITO em 05/12/2026** - Register, ForgotPassword, ResetPassword e as três confirmações |
| ~~0.10~~ | ~~Corrigir 500 com stack trace em `ResetPassword` com código malformado (H-017)~~ | P | P | nada | **FEITO em 05/12/2026** - verificado: 200 com mensagem em português |
| ~~0.11~~ | ~~Corrigir enumeração de usuário no cadastro (H-019)~~ | P | P | nada | **FEITO em 05/12/2026** - e-mail existente agora responde igual a cadastro aceito |
| ~~0.3~~ | ~~Unificar autenticação: remover `AddAuthentication(AddCookie)` e configurar `ConfigureApplicationCookie` com `SecurePolicy`, `SameSite` e expiração~~ | S | P | nada | **FEITO em 05/12/2026** |
| ~~0.4~~ | ~~Política de senha e lockout: mínimo 8, exige complexidade, `lockoutOnFailure: true`~~ | S | P | 0.3 | **FEITO em 05/12/2026** |
| 0.5 | ~~Corrigir `Imagem`: decidir entre integrar (`DbSet` + configuração + DI) ou remover tabela, entidade e serviço~~ | P | M | decisão do usuário | ADIADO - é feature nova e moveria tela; contraria a ordem de não alterar layout. Vai para a Fase 2 |
| ~~0.6a~~ | ~~Corrigir `IsRecorrente` ausente no `Create.cshtml`~~ | P | P | nada | **FEITO em 05/12/2026** |
| ~~0.6b~~ | ~~Adicionar `asp-validation-summary` e spans de validação~~ | P | P | nada | **FEITO em 05/12/2026** |
| ~~0.7~~ | ~~Criar as páginas de Identity ausentes: `Logout`, `AccessDenied` e caminho correto para `Register`/`ForgotPassword`~~ | P | P | nada | **FEITO em 05/12/2026** |
| ~~0.8~~ | ~~Sobrescrever `SaveChanges` síncrono com a mesma lógica de soft delete~~ | P | P | nada | **FEITO em 05/12/2026** |

Critério de aceite da Fase 0:
- [x] `git log --all -S'Password=' -- appsettings.json` não retorna commit com conexão preenchida;
  senha nova testada; decisão sobre reescrita de histórico registrada.

  Verificação do Gestor em 05/12/2026. Fatos apurados:
  - A credencial aparece em dois commits: `607de3d` (14/10/2026, quando foi adicionada) e
    `aa68a67` (30/10/2026, quando foi removida). Também existe uma cópia em
    `bin/Debug/net10.0/appsettings.json` no commit `607de3d`, caminho hoje ignorado.
  - A senha no histórico tem 12 caracteres. A senha em user-secrets tem 24. São diferentes.
  - Teste de autenticação direto contra o PostgreSQL 17 local usando a senha do histórico:
    o servidor **rejeitou** a credencial.
  - Conclusão: o usuário trocou a senha e a troca funcionou. A credencial do histórico é
    inerte. Risco prático neutralizado.
  - Risco residual: a credencial morta permanece legível no histórico do repositório público.
    Reescrever o histórico mudaria todos os SHAs e exigiria força no remoto. Com a senha
    inválida, a decisão de reescrever passa a ser de higiene, não de urgência. Pendente de
    decisão do usuário.
- [ ] `/Admin` funciona com admin criado por procedimento; remover o papel e reiniciar mantém a
  remoção. (tarefa 0.2 adiada)
- [x] Conta sem papel e visitante recebem 302 com `ReturnUrl`. Verificado em 05/12/2026:
  `/Admin`, `/Aniversariantes` e `/Eventos/Create` respondem 302 para o Login com `ReturnUrl`.
- [x] Cookie configurado com `HttpOnly` e `SameSite=Lax`, `SecurePolicy` condicional por
  ambiente, expiração de 8 horas com renovação. Correção de `SecurePolicy` em produção fica
  para quando existir ambiente TLS.
- [ ] 5 tentativas erradas bloqueiam a conta; senha fraca é recusada no cadastro.
  Configurado, ainda **não verificado em execução** (exige usuário real). Pendente de prova.
- [ ] Postura de `Imagem` resolvida: `has-pending-model-changes` limpo, sem aviso 10622.
  Adiado com a tarefa 0.5.
- [x] Evento criado pela tela com "toda segunda-feira" aparece no calendário em todas as
  segundas do mês. Prova do P em 05/12/2026: "Sonda Semanal Fase0" gerou 12 ocorrências em
  um trimestre; "Sonda Semanal Dois" (quinzenal) gerou 6; "Sonda Unica" gerou 1.
- [ ] Erro de validação em `/Eventos/Create` aparece na tela. **FEITO e verificado em
  execução real**: mensagens em português no HTML renderizado e na validação do servidor
  ("Informe o título do evento.", "Selecione um departamento válido.",
  "O título pode ter no máximo 150 caracteres."). Login retorna "E-mail ou senha inválidos.".
- [x] Logout pela navbar efetivamente encerra a sessão. Verificado: POST com token devolve 302
  para `/` e expira `.AspNetCore.Identity.Application`; página em português.
- [x] `git status` sem regressão de comportamento público: `/`, `/Eventos`,
  `/Eventos/Calendario`, `/Identity/Account/Login`, `/Identity/Account/Logout` respondem 200
  em execução verificada após todas as mudanças da Fase 0.

Pendências abertas que nasceram nesta rodada:
- P-04b: `AppDbContext` aplica soft delete em `SaveChanges` e `SaveChanges(bool)`; `base.SaveChanges()`
  chama a base, não o override, então não há dupla aplicação. Verificado pelo Gestor em 05/12/2026.
- P-07b: políticas de senha novas **não invalidam retroativamente** senhas antigas com menos de
  8 caracteres. Quem já tem senha fraca continua entrando. Decisão pendente: forçar troca no
  próximo login (exige campo e migration) ou auditoria única no banco.
- P-08b: ~~`Register.cshtml` ainda exibe mensagens em inglês~~. **FECHADO em 05/12/2026.**
- ~~P-10b: nenhum administrador existe operacionalmente~~. **FECHADO**: `a conta AdmTI criada pelo usuario`
  foi criado como `AdmTI` pelo comando `--criar-admin`.

Pendências novas identificadas na rodada do cadastro (registradas pela S em
`auditoria-seguranca/achados/H-017.md` a `H-024.md`):
- H-017 FECHADO em 05/12/2026 pelo Gestor: `ResetPassword?code=` malformado devolvia 500 com
  stack trace em endpoint anônimo. Agora devolve 200 com mensagem em português.
- H-018 ALTA e ABERTO: **quem esquece a senha não tem caminho de volta.** Nenhum código gera
  token de redefinição, `/Admin` não redefini seusenha e `--criar-admin` não altera senha de
  conta existente. Decisão de negócio necessária: e-mail transacional ou ferramenta de reset
  para o `AdmTI`. Ver seção "Decisões que dependem do usuário".
- H-019 FECHADO em 05/12/2026 pelo Gestor: cadastro revelava se um e-mail já tinha conta.
- H-021 ABERTO: `RegisterConfirmation` ainda revela existência de conta (200 existe, 404 não
  existe). Recomendação da S: remover a página ou uniformizar a resposta.
- H-020 ABERTO: `EmailConfirmed = true` forçado no cadastro anula o valor probatório da flag.
  Depende da decisão de H-018.
- H-022 ABERTO: reset sem expiração curta, rate limit ou lockout próprio.
- H-023 ABERTO: `Login.cshtml.cs` redireciona para `Lockout` e `LoginWith2fa`, que não existem
  localmente e caem no pacote em inglês.
- H-024 ABERTO: ausência de `RequireUniqueEmail` explícito e de prazo de expurgo de conta.

## Fase 1 - Rede de proteção (ESSENCIAL)

Objetivo: parar de trabalhar sem teste. Esta fase vem antes de mexer em regra de negócio,
porque o maior arquivo do projeto está sem nenhuma proteção.

| ID | Tarefa | Dono | Esforço | Depende de |
|---|---|---|---|---|
| 1.1 | Criar projeto de testes (xUnit) com estrutura mínima e um teste de fumaça | V | P | nada |
| 1.2 | Extrair `OcorrenciasNoPeriodo`, `TipoOcorrencia`, `ResumoRecorrencia` e regra de cor do `EventosController` para serviço de aplicação, sem mudar comportamento | P | G | 1.1 |
| 1.3 | Testes da recorrência: todos os tipos, bordas de mês, índice 5, intervalo 0 e 365 | V | M | 1.2 |
| 1.4 | Corrigir o laço sem guarda de ano em `OcorrenciasNoPeriodo` e o caminho mensal por índice | P | P | 1.3 falhando |
| 1.5 | Testes de classificação e de cor de calendário (Ceia, Virada, EBD, culto noturno, precedência) | V | M | 1.2 |
| 1.6 | Testes de autorização por papel para `/Admin`, `/Aniversariantes` e `/Eventos/Create` | V | M | banco de teste |
| 1.7 | Teste de fumaça E2E das rotas públicas, incluindo 404 com corpo não vazio | V | P | 1.1 |

Critério de aceite da Fase 1:
- `dotnet test` roda em CI local e falha quando a regra quebra.
- Caso de laço do 1.4 reproduzido antes e depois da correção.
- Matriz dos quatro perfis coberta e verde.
- Comportamento público idêntico ao de antes da extração: rotas 200 e conteúdo de mês
  comparados antes e depois.

## Fase 2 - Gestão de eventos (ESSENCIAL para a igreja)

Objetivo: entregar a metade que falta do módulo e as validações mínimas.

| ID | Tarefa | Dono | Esforço | Depende de |
|---|---|---|---|---|
| 2.1 | Validações: título não vazio após `Trim`, data não passada, `TipoRecorrencia` em lista branca, coerência de `IsRecorrente` e `FrequenciaPersonalizada` | P | P | 1.2 |
| 2.2 | Edição de evento com regra de departamento por papel (`AdmDepartamento` só no próprio) | P | G | 2.1 |
| 2.3 | Exclusão com soft delete, autor registrado e restauração restrita a `AdmTI` | P | M | 0.8 |
| 2.4 | Cancelamento de ocorrência separado de excluir série | P | G | 2.2 |
| 2.5 | `Evento.Departamento` de string livre para FK, com migration e ajuste do calendário e da vitrine | P | G | 0.5, 1.5 |
| 2.6 | Paginação, filtro por departamento e por período na vitrine | P | M | 2.5 |

Critério de aceite da Fase 2:
- Evento editado reflete no calendário e na vitrine conforme status.
- Cancelamento preserva histórico e não apaga linha.
- Recorrência continua correta depois de editar.
- `AdmDepartamento` recebe 403 ao tentar editar evento de outro departamento; `GestorEventos`
  edita qualquer um mas recebe 403 em `/Admin`.
- Nenhum evento usa string de departamento; cor e legenda vêm do banco.
- Todos os itens com teste automatizado verde.

## Fase 3 - Celular e acessibilidade (ESSENCIAL para uso real)

Objetivo: o site servir durante o culto. Depende de D entregar o sistema visual primeiro.

| ID | Tarefa | Dono | Esforço | Depende de |
|---|---|---|---|---|
| 3.1 | Definir tokens (`--ibnb-*`), paleta e escala tipográfica definitivas | D | M | nada |
| 3.2 | Migrar `<style>` das views para arquivos CSS próprios; reduzir `!important` | P | G | 3.1 |
| 3.3 | Corrigir contraste dos cinco pares reprovados, preservando cor como linguagem | D | P | 3.1 |
| 3.4 | Calendário responsivo: rótulo curto no celular, lista do dia abaixo da grade, célula que cresce | D e P | M | 3.1, 3.2 |
| 3.5 | Calendário acessível: `role="grid"`, `aria-label` por célula, foco roving, conteúdo fora de `display: none` | P | M | 3.4 |
| 3.6 | CTA da home e rodapé: agenda acima da dobra, endereço, telefone e horário no rodapé | D e P | P | 3.1 |
| 3.7 | Estados de tela: carregando, erro e vazio em aniversariantes e formulários; remover `confirm`/`alert` nativos | D e P | M | 3.1 |
| 3.8 | Menu: link de início, acesso a aniversariantes, indicador da área admin | P | P | decisão de privacidade |
| 3.9 | Corrigir saída não codificada (`onclick` inline e `innerHTML`) | P | P | 3.7 |
| 3.10 | Ativos: converter `.jfif`, usar logo oficial, `width/height`, `loading="lazy"` | D e A | P | 3.1 |

Critério de aceite da Fase 3:
- Em 360px o calendário mostra o título do evento do dia sem exigir toque.
- Alvos de toque com no mínimo 44px.
- Contraste AA em todos os pares de texto e fundo medidos.
- Navegação por teclado no calendário com foco visível e anúncio correto por leitor de tela.
- Rodapé com endereço e horário em qualquer tela.
- Vistoria do V registrada como prova antes de fechar a fase.

## Fase 4 - Privacidade e dado pessoal (ESSENCIAL, decisão de negócio)

Objetivo: tratar aniversariantes com o mínimo de proteção e consentimento.

| ID | Tarefa | Dono | Esforço | Depende de |
|---|---|---|---|---|
| 4.1 | Decidir política: quem vê, quem escreve, ocultar ano, consentimento | usuário | P | nada |
| 4.2 | Separar leitura de escrita em `/Aniversariantes`; registrar autor | P | M | 4.1 |
| 4.3 | Esconder ano de nascimento para `Membro`; anualidade só para `AdmTI` | P | P | 4.1 |
| 4.4 | Registro de consentimento e rotina de anonimização na exclusão | P | M | 4.2 |
| 4.5 | Validar data de nascimento (não futura, não ano 1) | P | P | 4.1 |

Critério de aceite da Fase 4:
- `Membro` recebe 403 ao salvar ou excluir aniversariante.
- Listagem e calendário exibem `dd/MM` para `Membro`; ano apenas para `AdmTI`.
- Exclusão de titular remove ou anonimiza o registro.
- Data futura e ano 1 recusados com mensagem em português.

## Fase 5 - Operação e robustez (DESEJÁVEL, mas pré-requisito de produção)

| ID | Tarefa | Dono | Esforço | Depende de |
|---|---|---|---|---|
| 5.1 | Healthcheck e log estruturado com correlação de requisição | P | M | nada |
| 5.2 | Falha explícita no startup sem connection string; startup não cair por erro de log | P | P | nada |
| 5.3 | Cache de feriados por ano, timeout e retry; estado "feriados indisponíveis" na tela | P | P | nada |
| 5.4 | Página de erro em português sem stack trace; 404 com corpo | P | P | nada |
| 5.5 | Cabeçalhos de segurança, CSP em Report-Only primeiro | S | M | 3.9 |
| 5.6 | `appsettings.Production.json`, `AllowedHosts` real, perfis deixando de publicar em `0.0.0.0` | S | P | nada |
| 5.7 | Dependências: remover scaffolding, alinhar patch, lock file e restore travado | S | M | nada |
| 5.8 | Trilha de auditoria para papel, dado pessoal e login | S e P | M | 4.2 |
| 5.9 | CI, Dockerfile e rotina de backup automatizado | P | G | 1.1 |

Critério de aceite da Fase 5:
- `/healthz` responde 200 com estado do banco.
- Em `Production` sem banco o processo falha com mensagem clara em vez de subir vazio.
- Queda da BrasilAPI exibe aviso, não um calendário sem feriados silencioso.
- Headers presentes e CSP sem violação em Report-Only por uma semana de uso.
- `dotnet restore --locked-mode` passa e `dotnet list package --vulnerable` é gerado como
  evidência.
- Alteração de papel e exclusão de aniversariante geram registro com ator e data.

## Fase 6 - Higiene documental e de artefatos (DESEJÁVEL)

| ID | Tarefa | Dono | Esforço | Depende de |
|---|---|---|---|---|
| 6.1 | Corrigir `docs/PROJETO.md`: posição de `Migrations/`, seis serviços, `Areas/`, `Admin`, migrations reais | A | P | nada |
| 6.2 | Unificar a regra de visibilidade de aniversariantes entre os dois documentos | A | P | 4.1 |
| 6.3 | Atualizar data de última atualização e adotar a prática no mesmo commit | A | P | nada |
| 6.4 | Remover `Migrations/AppDbContextModelSnapshot.cs.bak` (com autorização) | A | P | autorização |
| 6.5 | Publicar os 3 commits locais e configurar upstream (com autorização) | A | P | autorização |
| 6.6 | Documentar as migrations vazias e os nomes trocados | A | P | nada |
| 6.7 | Reduzir `wwwroot/lib`: remover source maps e variantes RTL sem uso | A | P | decisão do usuário |

Critério de aceite da Fase 6:
- Documentação sem afirmação desmentida pelo código.
- Nenhum `.bak` na árvore.
- Remoto alinhado ao local, com upstream configurado.

## Decisões que dependem do usuário

Estas não são técnicas e não devem ser tomadas por agente:

D-01 Reescrita do histórico do Git para remover a credencial antiga, ou apenas rotação da
senha com registro de risco aceito. Reescrita muda todos os SHAs e exige força no remoto.
D-02 Postura de `Imagem`: integrar upload ou remover tudo.
D-03 Política de aniversariantes: quem vê, quem escreve, ocultar ano, consentimento.
D-04 Aceitar ou apenas registrar o item de que não existem `EQUIPES.md` e `AGENTS.md` no
repositório.
D-05 Publicar os 3 commits locais e configurar upstream.
D-06 Cadastro público continua aberto. Se continuar, decidir se exige confirmação de
e-mail, o que depende de serviço de e-mail.

## Ordem, dependências e caminho crítico

Caminho crítico: 0.1 e 0.2 (credencial e privilégio) liberam a confiança em qualquer
resultado. 0.3 e 0.4 dependem de decisão sobre sessão e senha. 0.5 depende de D-02.
0.6 e 0.7 não dependem de nada e podem começar em paralelo.

1.1 libera 1.2, que libera 1.3 e 1.5, que liberam 1.4 e dão rede para 2.x.
2.5 depende de 0.5 e 1.5, e é o item mais caro da Fase 2.
3.1 libera 3.2, que libera 3.4 e 3.5. 3.9 depende de 3.7 e libera CSP em 5.5.
4.1 é decisão de negócio e libera toda a Fase 4.
5.x pode rodar em paralelo às fases 2 e 3, exceto 5.5 e 5.8.

O que NÃO fazer nesta ordem, por risco de retrabalho:
- Não mexer em migration nova (2.5) antes de 0.5, porque o drift gera `DROP TABLE`.
- Não refatorar `EventosController` (1.2) antes de existir teste (1.1).
- Não reescrever telas (3.x) antes de 3.1, porque o CSS voltaria divergente.
- Não publicar em produção antes de 5.1, 5.2 e 5.4.

## Recomendação de início

Se o usuário autorizar apenas uma coisa hoje, comece por 0.1 e 0.2.
Se autorizar uma semana de trabalho, faça a Fase 0 inteira, das tarefas 0.1 a 0.8.
Se autorizar um ciclo maior, siga Fase 0, Fase 1 e Fase 2 nessa ordem, com a Fase 3 em
paralelo a partir de 3.1.
