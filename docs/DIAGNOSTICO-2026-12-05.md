# Diagnóstico consolidado - IBNB

Data: 05/12/2026
Autor: Gestor de Projeto (G)
Escopo: avaliação inicial, somente leitura. Nenhum arquivo de código foi alterado.
Participaram: Arquivista (A), Pedreiro (P), Designer (D), Segurança (S), Vistoriador (V).

Registros de origem:
- Inventário: parecer de A (não persistido em arquivo nesta rodada).
- Segurança: `auditoria-seguranca/` (16 achados, índice, triagem e encaminhamentos).
- Técnico, experiência e qualidade: pareceres consumidos por este documento.

## Como ler

Cada afirmação está marcada:
- FATO: verificado por arquivo, por execução ou por comando de leitura.
- HIPÓTESE: inferência plausível, não reproduzida.
- RECOMENDAÇÃO: ação sugerida, ainda não autorizada.

Nada aqui foi implementado. A execução depende de autorização do usuário.

## 1. Visão geral

FATO: o IBNB é um site institucional com agenda, projeto único ASP.NET Core MVC em
`net10.0`, sem solução (`.sln`), sem projeto de testes, sem CI e sem configuração de
produção. Tem 31 commits, um autor, branch `main`, sem upstream configurado.

FATO: a vitrine pública funciona de verdade. Home, calendário mensal, próximos eventos,
versículo do dia e feriados respondem 200 e renderizam conteúdo. A criação de evento,
o cadastro de aniversariantes e a administração de papéis estão implementados.

FATO: a metade de escrita do módulo de eventos não existe. Não há edição, exclusão,
cancelamento nem exceção de recorrência em nenhum ponto do código.

FATO: a documentação interna (`docs/PROJETO.md`, `docs/REGRAS-DE-NEGOCIO.md`) é acima da
média, declara as próprias dívidas e define um roadmap em seis fases. Ela diverge do
código em pontos específicos, listados na seção 9.

Conclusão de gestão: a obra está em pé e a fachada está pronta. A estrutura interna tem
três quebras que o compilador não vê e uma dívida de teste de 100%.

## 2. Arquitetura e tecnologias

FATO, stack instalada e em uso:
- .NET 10 (SDK 10.0.400 ativo; 10.0.303 também instalado), ASP.NET Core MVC.
- EF Core 10 com Npgsql; ferramenta `dotnet ef` 10.0.13 contra runtime 10.0.14
  (desalinhamento de versão da própria ferramenta).
- PostgreSQL, base `ibnb_db` local.
- ASP.NET Core Identity com cookie.
- Razor, Bootstrap 5.3.3, jQuery 3.7.1 vendorizados em `wwwroot/lib` (9,3 MB).
- `pt-BR` como cultura padrão; fuso `America/Sao_Paulo` no versículo do dia.

FATO, arquitetura observada: MVC de camada única. `Areas/` existe apenas para a Razor
Page de Login do Identity. As camadas alvo descritas em `docs/PROJETO.md` seção 3.1
(`Domain/`, `Application/`, `Infrastructure/`) não existem no disco e devem ser lidas
como plano, não como realidade.

FATO: `EventosController` concentra regra de domínio. São 24 KB e nove métodos privados
estáticos que calculam recorrência, classificação de ocorrência, cor e legenda. É o maior
risco de regressão do projeto porque nada o protege.

FATO: pasta `Models/Services/` com namespace `IBNB.Services`. Pasta e namespace divergem,
sem prejuízo funcional.

FATO, pipeline: ordem de middleware correta (StaticFiles, Routing, Authentication,
Authorization, RazorPages, ControllerRoute). `UseHttpsRedirection` e `UseHsts` só fora de
Development.

## 3. Módulos e funcionalidades existentes

Módulos identificados a partir das rotas e dos arquivos:

| Módulo | Rotas | Estado |
|---|---|---|
| Home e vitrine | `/` | Concluído |
| Calendário mensal | `/Eventos/Calendario` | Concluído na função, frágil na tela |
| Próximos eventos | `/Eventos` | Concluído na função |
| Criação de evento | `/Eventos/Create` | Parcial, com defeito de campo |
| Gestão de evento | inexistente | Ausente |
| Aniversariantes | `/Aniversariantes` | Concluído, com ressalva de privacidade |
| Departamentos | leitura em `/Admin` e selects | Esboço, sem CRUD |
| Identity e login | `/Identity/Account/Login` | Parcial, quebrado na navegação |
| Administração de papéis | `/Admin` | Concluído, inalcançável na prática |
| Versículo do dia | serviço na home | Concluído |
| Feriados | BrasilAPI | Parcial, sem cache |
| Upload de imagens | nenhum | Ausente, com código órfão |

## 4. Estado atual de cada módulo

Marcas: CONCLUÍDO, PARCIAL, ESBOÇO, AUSENTE. Toda marca exige evidência.

### Home - CONCLUÍDO
FATO: `HomeController.Index` injeta `VersiculoDoDiaService`, monta `HomeViewModel` e trata
nulo. A view tem marca, faixa do versículo com modal, história, horários fixos e convite
com endereço e link do Google Maps.

FATO: `Home/Privacy` é o texto padrão do template em inglês ("Use this page to detail your
site's privacy policy."), e o rodapé aponta para ela.

### Calendário - CONCLUÍDO na função
FATO: grade do mês, navegação anterior e seguinte, feriados via BrasilAPI, eventos
recorrentes expandidos, supressão do culto noturno comum quando há Ceia, aniversariantes
apenas para autenticado, contagens reais do mês.
FATO: validação de `mes` e `ano` existe, mas o limite inferior de `ano` não é respeitado:
`?mes=2&ano=1999` devolve fevereiro de 1999.

### Próximos eventos - CONCLUÍDO na função
FATO: janela de 15 dias, no máximo 5 cards, deduplicação por título, ordem cronológica,
linha do tempo com gradiente montado a partir das cores dos cards.

### Criação de evento - PARCIAL com defeito funcional
FATO: `Create.cshtml` não envia o campo `IsRecorrente` nem `enctype` de upload. Resultado:
todo evento criado pela interface nasce com `IsRecorrente = false` e o recorrência é
forçada para `"Nunca"`. Toda a engenharia de recorrência do controller fica inutilizável
pela tela.

FATO: `Create.cshtml` não tem `asp-validation-summary`. Erros de nível de modelo, como
"Selecione um departamento válido", são gravados e não aparecem em lugar nenhum.

### Gestão de evento - AUSENTE
FATO: não existe `Edit`, `Delete`, `Details` nem cancelamento. `Remove()` nunca é chamado
em `Evento`, então o soft delete de evento é inalcançável pela aplicação.

### Aniversariantes - CONCLUÍDO
FATO: controller completo com lista, partial de formulário, salvar (criar e atualizar) e
excluir com soft delete real, protegido por `Politicas.Membros`, com antiforgery nas
escritas.

Ressalva: a data de nascimento completa fica visível a qualquer perfil `Membro`, sem
consentimento e sem minimização. Mesmo perfil pode escrever.

### Departamentos - ESBOÇO
FATO: entidade, tabela com `Slug` único, seed de Homens, Mulheres e Jovens, vínculo com
usuário e leitura em `/Admin` e nos selects. Não existe nenhuma action que crie, edite ou
exclua departamento.

### Identity e login - PARCIAL, quebrado na navegação
FATO: a página de Login funciona e está protegida por antiforgery.
FATO: os links de "Registrar como novo usuário" e "Esqueceu a senha?" apontam para páginas
que não existem no disco. O logout é um POST para `/Identity/Account/Logout`, página
também inexistente.
FATO: `Register` responde 200 porque vem do pacote `Microsoft.AspNetCore.Identity.UI`, não
de código do repositório. O link do Login usa caminho relativo e não chega na página.
Consequência prática: nenhum usuário consegue sair da conta pela interface.

### Administração de papéis - CONCLUÍDO, inalcançável na prática
FATO: `/Admin` restrito a `AdmTI`, com atribuição de papel e departamento, guarda contra
autodestituição, validação de papel e exigência de departamento para `AdmDepartamento`.
FATO: nenhum `AdmTI` é criado, porque `SeedAdmin:Email` e `SeedAdmin:Password` não estão
configurados em nenhum arquivo nem nos user-secrets. Sem `AdmTI`, ninguém recebe `Membro`
e `/Aniversariantes` fica inalcançável.

### Versículo do dia - CONCLUÍDO
FATO: 365 entradas no seed, zero referências duplicadas, tradução única, cache até a
meia-noite seguinte, escolha por `UltimaExibicao` com nulos primeiro, tratamento de
corrida com `DbUpdateException` e `ChangeTracker.Clear()`.

Ressalva: falha de banco é silenciada e a home fica sem versículo sem aviso.

### Feriados - PARCIAL
FATO: funciona, mas sem cache, sem timeout, sem retry, com `catch` vazio. Falha externa
devolve lista vazia e o calendário passa a mentir sem avisar.

### Upload de imagens - AUSENTE
FATO: `Models/Imagem.cs` existe, a tabela `Imagem` existe no banco, `ImagemService.cs`
existe, `EventoViewModel.ImagemUpload` existe e o controller ignora tudo. `ImagemService`
não é registrado no DI e não é referenciado por nenhum arquivo. É código morto de ponta a
ponta que aparenta estar pronto.

## 5. Problemas técnicos identificados

### Quebras que o build não vê (FATO)
FATO: `dotnet build` passa com 0 erros e 5 avisos. Os problemas abaixo não aparecem nele.

P-01 Drift de modelo confirmado. `AppDbContext` não declara `DbSet<Imagem>`, mas a
migration e o snapshot criam a tabela. Em execução o EF emite o aviso 10622 sobre `Evento`
com filtro global e `Imagem` como FK obrigatória. Consequência: a próxima migration tende a
gerar `DROP TABLE` ou reconfiguração não intencional.

P-02 Recorrência inoperante pela interface. Ver seção 4, criação de evento.

P-03 Soft delete contornável. `AppDbContext` sobrescreve `SaveChangesAsync`, não
`SaveChanges`. Hoje só o caminho assíncrono é usado, o que torna o defeito latente, não
ativo.

P-04 `Imagem` e `ImagemService` órfãos e a tabela no banco. Ver seção 4.

### Defeitos de regra e de validação (FATO)
P-05 Laço potencialmente infinito em `OcorrenciasNoPeriodo`. O `for` que percorre o período
não tem guarda de ano, e em ramos do `switch` a variável de data não avança em todos os
caminhos. É chamado para todos os eventos a cada visita ao calendário.

P-06 Nenhuma validação de negócio na criação de evento: título com apenas espaços é aceito,
data no passado é aceita, `TipoRecorrencia` aceita string livre e um valor inválido faz o
evento desaparecer do calendário em silêncio.

P-07 `DataNascimento` de aniversariante aceita ano 1 e datas futuras, porque o tipo é valor
e `[Required]` nunca dispara.

P-08 `IntervaloRecorrencia` tem default 0 no banco e 1 na entidade; linhas antigas guardam
estado inválido, corrigido apenas em memória.

P-09 `IsAtivo` tem default `false` na migration de soft delete. Dados preexistentes
nasceram inativos.

P-10 404 devolve corpo vazio de 0 byte. O visitante que erra um link vê tela em branco.

### Migrations (FATO)
P-11 Duas migrations com `Up` e `Down` vazios: `AdicionarAniversariantes` e `AddIdentity`.
P-12 Migration com nome alheio ao conteúdo: `AddSoftDelete` cria o schema inteiro de
Identity; `VersiculosDoDia` cria a tabela `Imagem` e altera colunas de Identity.
P-13 `AppDbContextModelSnapshot.cs.bak` no diretório de migrations, fora do git, 11 dias
mais velho que o snapshot atual.

### Consulta e desempenho (FATO)
P-14 `_context.Eventos.ToListAsync()` sem filtro, sem `AsNoTracking` e sem paginação em
duas actions, carregando a tabela inteira por requisição.
P-15 Nenhum índice em `Eventos`.
P-16 Admin faz N+1 de `GetRolesAsync` por usuário listado.

### Operação (FATO)
P-17 Sem healthcheck: `/healthz` e `/health` respondem 404.
P-18 Sem log estruturado, sem correlação de requisição no log, sem CI, sem Docker, sem
`appsettings.Production.json`.
P-19 Connection string vazia em `appsettings.json` gera erro enganoso
("The ConnectionString property has not been initialized") em vez de falha explícita de
configuração.
P-20 Startup derruba a aplicação quando o logger do Windows EventLog não tem permissão: o
`LogError` do seed lança `Win32Exception (5)` e o `AggregateException` não tratado mata o
processo antes do listener. HIPÓTESE: é específico deste ambiente, mas expõe que o único
ponto de registro de falha do startup não tem proteção.

## 6. Avaliação de segurança e qualidade

### Segurança
FATO: não há achado Crítico. Há três Altos, sete Médios e dois Baixos.
Registro completo em `auditoria-seguranca/`, índice e triagem incluídos.

O risco mais grave é uma cadeia, não um bug isolado:

S-01 ALTO. Credencial de banco no histórico do Git, em repositório público. Verificado
neste diagnóstico: o commit `607de3d` tem connection string preenchida com Host, Database,
Username e Password; o commit `aa68a67` a esvaziou depois. O histórico é permanente e o
repositório é público. Tratar a senha como comprometida.

S-02 ALTO. Admin inicial criado por senha vinda de configuración em todo startup, e o papel
`AdmTI` é re-concedido a cada reinício: revogar pelo `/Admin` não sobrevive a restart.

S-03 ALTO. Política de autenticação fraca: senha mínima de 6 caracteres sem exigência de
símbolo, `lockoutOnFailure: false` explícito, sem confirmação de e-mail, sem 2FA.

S-04 MÉDIO. CORS degenerado para `*` por efeito de `.WithStaticAssets()`, sem `AddCors`
declarado.

S-05 MÉDIO. Dois esquemas de cookie concorrentes: `AddAuthentication(AddCookie)` e
`AddDefaultIdentity`, sem `ConfigureApplicationCookie`, sem `SecurePolicy`, `SameSite` ou
expiração explícitos.

S-06 MÉDIO. Sem CSP, `X-Frame-Options`, `nosniff` ou `Referrer-Policy`. Perfis publicam em
`http://0.0.0.0:5084`, ou seja, na rede local sem TLS.

S-07 MÉDIO. Aniversariantes expõem data completa sem consentimento nem minimização, e o
mesmo perfil que lê escreve, sem autor registrado (`DeletedPor` existe e não é preenchido).

S-08 MÉDIO. Saída não codificada em dois pontos: nome em atributo `onclick` inline e
resposta injetada por `innerHTML`.

S-09 MÉDIO. Upload sem validação de conteúdo, tamanho ou magic bytes; destino dentro de
`wwwroot`. Inerte hoje porque o endpoint ignora o arquivo, armado para quando ligar.

S-10 MÉDIO. Página de erro do template, `AllowedHosts: *`, sem configuração de produção.

S-11 MÉDIO. Dependências desalinhadas (10.0.3, 10.0.13, 10.0.14, 10.0.15) e pacote de
scaffolding em produção.

S-12 MÉDIO. Sem trilha de auditoria para alteração de papel, de dado pessoal ou de login.

S-13 e S-14 BAIXOS. Autocadastro aberto sem rate limit; GET da home grava no banco.

Verificado e aceitável, para não gerar retrabalho: nenhum `Html.Raw`, nenhum
`FromSqlRaw`, antiforgery em todas as escrituras observadas, `LocalRedirect` no login
fechando open redirect, nome de arquivo de upload em GUID fechando path traversal,
user-secrets já em uso e nenhum segredo em arquivo rastreado hoje.

### Qualidade
FATO: cobertura de teste é zero. Um projeto, nenhum arquivo de teste, nenhuma referência a
xUnit, NUnit, MSTest, Moq ou coverlet.

FATO: o DoD do próprio projeto exige "autorização testada". O critério não é cumprido.
São 4 de 7 critérios cumpridos: autorização testada reprova, dados de teste reprova, e o
critério de migration é parcial por causa do drift.

FATO, verificação HTTP real em cópia temporária: rotas públicas respondem 200; `/Admin`,
`/Aniversariantes` e `/Eventos/Create` respondem 302 para login, sem vazamento; 404 tem
corpo vazio; `PUT /Eventos` responde 200 porque as actions não têm `[HttpGet]` explícito.

FATO: nenhum `.Result`, `.Wait()`, `async void`, `Task.Run` ou `Thread.Sleep`.
`async`/`await` correto, `DbContext` bem escopado. Esses pontos estão bem.

FATO, churn e risco de regressão sem qualquer rede de proteção:
`Views/Eventos/Index.cshtml` 12 commits e 1.437 linhas alteradas;
`Views/Eventos/Calendario.cshtml` 6 commits e 1.005 linhas;
`EventosController.cs` 9 commits e 770 linhas.

## 7. Pendências e riscos

### Riscos por impacto
R-01 Crítico de negócio: credencial de banco comprometida em repositório público (S-01).
R-02 Alto: aplicação não pode ser operada com segurança nem revogar privilégio (S-02, S-03).
R-03 Alto: módulo de eventos entrega a metade da função prometida (P-02, ausência de edição).
R-04 Alto: próxima migration pode destruir a tabela `Imagem` por drift (P-01).
R-05 Médio: calendário é a tela mais usada no celular e é a mais frágil (ver seção 8).
R-06 Médio: qualquer refatoração em eventos pode quebrar silenciosamente (zero testes).
R-07 Médio: falha externa e falha de banco são mascaradas; o site pode mentir sem avisar.
R-08 Baixo: 31 commits locais não publicados e sem upstream; perda local apaga trabalho.

### Pendências abertas, por dono natural
Segurança (S): S-01 a S-12, na ordem da triagem em `auditoria-seguranca/_triagem/triagem.md`.
Pedreiro (P): P-01 a P-20, mais os encaminhamentos `_triagem/H-009`, `H-010`, `H-012`, `H-015`.
Designer (D): tokens e identidade, calendário mobile, contraste, estados de tela, navegação.
Vistoriador (V): criar projeto de testes e validar cada correção com prova.
Arquivista (A): documentação desatualizada, `.bak`, ativos sem uso.

## 8. Experiência do usuário

FATO: o site tem boa home e calendário ilegível no celular, que é justamente a tela usada
durante o culto. No breakpoint móvel o texto do evento é `display: none` e sobram
marcadores de 7 pixels sem rótulo.

FATO: 56 cores hex distintas para sete telas, zero custom properties, 66 `!important` em
`site.css` e 1.915 no CSS escopado gerado. O CSS de vitrine mora dentro das views: 366
linhas de `<style>` no `Calendario.cshtml` e cerca de 480 no `Index.cshtml` de eventos.

FATO: contraste abaixo de WCAG AA em cinco pares medidos, incluindo o laranja de aniversário
(2,57:1) e o cinza de data da vitrine (2,13:1).

FATO: o rodapé não tem endereço, telefone nem horário. O visitante no celular não encontra
onde fica a igreja sem rolar a home.

FATO: nenhum logo oficial é usado. A navbar mostra peixe e texto, e os três arquivos de
logo do repositório não são referenciados por nada.

FATO: a foto da família pastoral usa extensão `.jfif`, não padrão para web.

HIPÓTESE: na criação de evento, o formulário julga não dar sinal de erro ao usuário, porque
não há `asp-validation-summary`. FATO relacionado: as mensagens de validação visíveis estão
em inglês.

## 9. Divergências entre documentação e código

FATO:
- `docs/PROJETO.md` diz que "não existem roles efetivas". Falso: quatro papéis, três
  políticas e `[Authorize]` em três controllers estão aplicados.
- README diz que o registro de usuário funciona. O link do Login não chega na página e o
  logout não existe no projeto.
- `docs/PROJETO.md` diz que `Migrations/` é subpasta de `Data/`. No disco são pastas irmãs.
- `docs/PROJETO.md` descreve três serviços em `Models/Services/`. Existem seis.
- Nenhum documento cita `Areas/` nem `Views/Admin/`.
- `docs/PROJETO.md` e `docs/REGRAS-DE-NEGOCIO.md` divergem entre si sobre quem vê
  aniversariantes: "autenticados" em um, "`Membro` ou superior" no outro.
- Os dois documentos declaram última atualização em 24/11/2026, mas há commit de
  documentação em 30/11/2026.
- O usuário de teste `membro.teste@ibnb.local` é citado como existente e não aparece em
  nenhum arquivo do repositório.

FATO de gestão corrigido: o parecer do Vistoriador afirmou que o histórico anterior a
30/11/2026 é inalcançável. A verificação do Gestor desmente: `git rev-list --reverse`
começa em `4f7c101`, de 10/10/2026, e `git log --reverse` mostra a série completa de 31
commits. Não há perda de histórico.

FATO de gestão: não existem `EQUIPES.md` nem `AGENTS.md` no disco. As regras globais que
orientam os agentes não têm documento de origem no repositório. O único DoD disponível é a
seção 9 de `docs/REGRAS-DE-NEGOCIO.md`. Isso precisa de decisão do usuário, não de criação
unilateral.

## 10. Oportunidades de melhoria

RECOMENDAÇÃO, ordem sugerida:
1. Fechar a credencial exposta e estabilizar o privilégio de admin. Sem isso, nada mais é
   confiável.
2. Corrigir o drift de modelo antes de qualquer migration nova.
3. Consertar a criação de evento (campo `IsRecorrente`, validações, feedback de erro), o que
   devolve valor imediato à igreja.
4. Criar o projeto de testes junto com a extração das regras do `EventosController` para um
   serviço de aplicação, como o próprio `docs/PROJETO.md` seção 3.1 já prescreve.
5. Refazer o calendário para o celular, porque é a tela que decide se o site serve ao uso
   real.
6. Consolidar o sistema visual em tokens antes de continuar evoluindo telas, para não pagar
   o mesmo preço outra vez.
7. Instalar operação mínima: healthcheck, log estruturado, configuração de produção, backup
   automatizado.

## 11. Status do versionamento

FATO:
- Branch `main`, commit `a23fa5b`, árvore limpa, sem stash.
- Sem upstream configurado. `origin` existe (`github.com/20Catatal02/site-igreja-ibnb.git`),
  mas `origin/main` parou em `e11a170`. Há 3 commits locais não publicados.
- 31 commits, todos de um único autor, entre 10/10/2026 e 30/11/2026.
- Nenhuma tag. `.git/filter-repo/` presente: houve reescrita de histórico no passado.
- Única alteração não rastreada hoje: `auditoria-seguranca/`, material da equipe S, criado
  por esta rodada e copiado para o projeto pelo Gestor.

Nada foi commitado, ramificado ou publicado nesta rodada. Ações de versionamento aguardam
autorização.

## 12. O que este diagnóstico não cobre

FATO, limites declarados pelas equipes:
- Banco de dados real não foi exercitado: não há credencial disponível. Tudo que depende de
  banco foi avaliado por inspeção, não por execução. Nomeadamente: recorrência com dados
  reais, soft delete, seeders, autorização por papel autenticado e drift medido pela
  própria ferramenta (`dotnet ef migrations has-pending-model-changes`).
- Comportamento de JavaScript em execução e medição em viewport real não foram feitos com
  navegador; os cenários de responsividade são riscos calculados a partir do CSS.
- Nenhum teste de acessibilidade com leitor de tela.
- Nenhum teste de carga ou de desempenho representativo.
