# Fluxo de identidade do IBNB

Documento de referência do cadastro, do login, do logout e da recuperação de senha.

- Autor: Arquivista (A)
- Data da primeira versão: 05/12/2026
- Escopo: somente leitura do código. Este documento descreve o que existe no disco, não
  o que se pretende construir. Nenhum arquivo de código foi alterado.
- Regra de redação: toda afirmação está marcada como FATO (verificado no arquivo, com
  caminho e linha) ou PENDENTE (depende de trabalho ainda não concluído).

Este documento complementa `docs/PROJETO.md`, `docs/REGRAS-DE-NEGOCIO.md`,
`docs/DIAGNOSTICO-2026-12-05.md` e `docs/PLANO-EXECUCAO-2026-12-05.md`. Onde houver
divergência, a seção 8 registra o conflito e não o esconde.

## Histórico de leitura do disco

O disco mudou durante a redação deste documento. As leituras ficam registradas porque a
diferença entre elas é informação, não ruído. Enquanto este documento era escrito, outro
agente criava as páginas locais de identidade em português.

| Leitura | Horário | Arquivos em `Areas/Identity/Pages/Account/` | O que havia |
|---|---|---|---|
| 1 | 05/12/2026 21:15:24 | 7 | `Login`, `Logout`, `AccessDenied` e `_ViewImports`. **Nenhuma página de cadastro ou de senha local**; todas vinham do pacote |
| 2 | 05/12/2026 21:16:28 | 11 | Entraram `Register`, `Register.cshtml.cs`, `RegisterConfirmation` e seu code-behind, todos em português |
| 3 | 05/12/2026 21:16:36 | 15 | Entraram `ForgotPassword`, `ForgotPassword.cshtml.cs`, `ForgotPasswordConfirmation` e seu code-behind |
| 4 | 05/12/2026 21:16:53 | 19 | Entraram `ResetPassword`, `ResetPassword.cshtml.cs`, `ResetPasswordConfirmation` e seu code-behind |
| 5 | 05/12/2026 21:17:19 | 19 | Sem mudança |
| 6 | 05/12/2026 21:17:41 | 19 | Sem mudança. **Este é o estado que este documento descreve** |

Conclusão do acompanhamento: a rodada de criação das páginas locais de cadastro e de
senha terminou às 21:16:44, e o conjunto parou de mudar às 21:16:44. Da leitura 4 em
diante a árvore está estável. As seções abaixo descrevem o estado da leitura 6.

Nomes, tamanhos e horários são cópia do disco, não estimativa.

## Como ler este documento

1. Inventário: quais páginas existem no disco e quais vêm do pacote NuGet.
2. Tabela de rotas.
3. Configuração do Identity transcrita de `Program.cs`.
4. Fluxo de cadastro.
5. Fluxo de recuperação de senha.
6. Comando `--criar-admin`.
7. Lacunas conhecidas.
8. Divergências entre a documentação anterior e o código.
9. O que deve mudar em `docs/PROJETO.md` e `README.md` (aguardando autorização).
10. O que ainda falta neste fluxo.

## 1. Inventário do fluxo de identidade

### 1.1 Duas origens de página

O projeto monta a área de identidade com páginas de duas origens diferentes, e as duas
convivem ao mesmo tempo:

| Origem | Como se reconhece | Onde está |
|---|---|---|
| Arquivo local | Existe um par `.cshtml` + `.cshtml.cs` (ou só `.cshtml`) dentro de `Areas/Identity/Pages/` | Repositório |
| Pacote NuGet | Não existe arquivo no repositório; a página vem compilada da DLL `Microsoft.AspNetCore.Identity.UI.dll` | `IBNB.csproj`, `PackageReference` da versão 10.0.13 |

Regra de precedência: quando existe arquivo local com a mesma rota de uma página do
pacote, o arquivo local vence. O pacote só serve as páginas que o projeto não substituiu.

### 1.2 Como distinguir, na prática

FATO, três verificações que respondem sem ambiguidade:

1. Busca no disco:
   `Get-ChildItem C:\Projeto\IBNB\Areas\Identity\Pages -Recurse -Filter *.cshtml`
   Se o arquivo não aparece, ele não é local.
2. Busca no projeto:
   `Select-String -Path C:\Projeto\IBNB\IBNB.csproj -Pattern "Microsoft.AspNetCore.Identity.UI"`
   Se retorna a referência do pacote, as páginas não substituídas continuam existindo.
3. Busca dentro da DLL (o pacote embute as páginas como recurso compilado, com nomes
   `Areas/Identity/Pages/V5/Account/...`):
   procurar a string `Areas/Identity/Pages/V5/Account/` no binário. FATO: nesta versão
   (10.0.13) aparecem 84 caminhos da variante V5 e 84 da variante V4, nenhum da V3.

A lista da seção 1.3 foi obtida lendo o binário instalado em
`C:\Users\<usuario>\.nuget\packages\microsoft.aspnetcore.identity.ui\10.0.13\lib\net10.0\Microsoft.AspNetCore.Identity.UI.dll`
e a cópia em uso em `C:\Projeto\IBNB\bin\Debug\net10.0\Microsoft.AspNetCore.Identity.UI.dll`
(937.296 bytes, assinatura de 04/10/2026).

Para saber qual página está de fato em uso em uma rota com arquivo local, não basta
inspecionar o arquivo: é preciso subir o site e olhar a resposta. O arquivo local sempre
vence, mas o conteúdo do arquivo local pode estar incompleto. Ver seção 7.2, item L-02.

### 1.3 Inventário de páginas

Estado no disco em 05/12/2026 às 21:17:41: **19 arquivos** na pasta
`Areas/Identity/Pages/Account/`.

Páginas que existem como arquivo local:

| Página local | Arquivo | Tamanho | Criado | O que é |
|---|---|---|---|---|
| `Login` | `Login.cshtml` | 2.077 bytes | 20:26:04 | Entrada. Em português |
| `Login` (modelo) | `Login.cshtml.cs` | 6.163 bytes | 21:07:38 | `PasswordSignInAsync` com `lockoutOnFailure: true`, mensagens em português |
| `Logout` | `Logout.cshtml` | 422 bytes | 20:26:05 | Saída. Em português |
| `Logout` (modelo) | `Logout.cshtml.cs` | 1.241 bytes | 20:26:08 | `SignOutAsync` |
| `AccessDenied` | `AccessDenied.cshtml` | 470 bytes | 20:31:40 | Acesso negado. Em português |
| `AccessDenied` (modelo) | `AccessDenied.cshtml.cs` | 407 bytes | 20:26:08 | Só `OnGet` |
| `Register` | `Register.cshtml` | 2.057 bytes | 21:16:14 | Cadastro. E-mail, senha e confirmação de senha |
| `Register` (modelo) | `Register.cshtml.cs` | 7.339 bytes | 21:16:21 | Cria a conta, marca e-mail como confirmado, entra autenticado, traduz erro do Identity |
| `RegisterConfirmation` | `RegisterConfirmation.cshtml` | 647 bytes | 21:16:24 | Aviso "conta criada". Não promete e-mail |
| `RegisterConfirmation` (modelo) | `RegisterConfirmation.cshtml.cs` | 1.558 bytes | 21:16:26 | Mostra a confirmação a partir do `email` na query |
| `ForgotPassword` | `ForgotPassword.cshtml` | 1.426 bytes | 21:16:28 | Pede o e-mail. Traz aviso explícito de que o sistema não envia e-mail |
| `ForgotPassword` (modelo) | `ForgotPassword.cshtml.cs` | 2.662 bytes | 21:16:32 | Registra o pedido em log; **não envia e-mail**; não revela se o e-mail existe |
| `ForgotPasswordConfirmation` | `ForgotPasswordConfirmation.cshtml` | 668 bytes | 21:16:35 | Aviso de pedido registrado, sem promessa de e-mail |
| `ForgotPasswordConfirmation` (modelo) | `ForgotPasswordConfirmation.cshtml.cs` | 430 bytes | 21:16:35 | Só `OnGet` |
| `ResetPassword` | `ResetPassword.cshtml` | 2.258 bytes | 21:16:38 | Define a nova senha. Campo oculto com o código |
| `ResetPassword` (modelo) | `ResetPassword.cshtml.cs` | 5.119 bytes | 21:16:42 | `ResetPasswordAsync` com código do Identity, traduz o erro |
| `ResetPasswordConfirmation` | `ResetPasswordConfirmation.cshtml` | 420 bytes | 21:16:44 | Confirma a troca |
| `ResetPasswordConfirmation` (modelo) | `ResetPasswordConfirmation.cshtml.cs` | 344 bytes | 21:16:44 | Só `OnGet` |
| `_ViewImports` | `_ViewImports.cshtml` | 40 bytes | 30/10 19:03 | Apoio, sem texto de tela |

Arquivos de apoio da área, presentes:

| Arquivo | Papel |
|---|---|
| `Areas/Identity/Pages/_ViewImports.cshtml` | Usings e TagHelpers da área |
| `Areas/Identity/Pages/_ViewStart.cshtml` | Fixa `Layout = "/Views/Shared/_Layout.cshtml"` para toda a área |
| `Areas/Identity/Pages/_ValidationScriptsPartial.cshtml` | Partial de validação |
| `Areas/Identity/Pages/Account/_ViewImports.cshtml` | Using do namespace dos modelos de página |

### 1.4 Páginas que continuam vindo do pacote

FATO: lista obtida cruzando as páginas que o pacote embute com as que o projeto não
sobrescreveu. Continua sendo `Microsoft.AspNetCore.Identity.UI` 10.0.13, em inglês.

Confirmação de e-mail:

- `Account/ConfirmEmail`
- `Account/ConfirmEmailChange`
- `Account/ResendEmailConfirmation`

Login complementar:

- `Account/Lockout` - conta bloqueada
- `Account/LoginWith2fa`
- `Account/LoginWithRecoveryCode`
- `Account/ExternalLogin`
- `Account/_StatusMessage`

Área `Account/Manage` (gestão de conta autenticada), toda do pacote:

- `Manage/Index`, `Manage/Email`, `Manage/ChangePassword`, `Manage/SetPassword`
- `Manage/PersonalData`, `Manage/DeletePersonalData`, `Manage/DownloadPersonalData`
- `Manage/TwoFactorAuthentication`, `Manage/EnableAuthenticator`, `Manage/Disable2fa`,
  `Manage/ResetAuthenticator`, `Manage/GenerateRecoveryCodes`, `Manage/ShowRecoveryCodes`
- `Manage/ExternalLogins`, `Manage/_Layout`, `Manage/_ManageNav`, `Manage/_StatusMessage`,
  `Manage/_ViewImports`, `Manage/_ViewStart`

Erro da área:

- `Error` (em `Areas/Identity/Pages/Error.cshtml`, do pacote)

### 1.5 O que isso significa hoje

FATO: o projeto já sobrescreveu as páginas que o usuário comum usa: entrar, sair,
cadastrar, pedir redefinição de senha e definir senha nova. Todas em português.

FATO: o que continua em inglês é o que o usuário comum não alcança no fluxo normal -
confirmação de e-mail (nunca acionada, ver seção 5), bloqueio por tentativas, 2FA, login
externo e a área de gestão de conta.

Consequência: o caminho do visitante está em português de ponta a ponta. O caminho de
exceção (conta bloqueada, 2FA) e o caminho de gestão de conta continuam em inglês.

## 2. Tabela de rotas

FATO. Endereços derivados do roteamento por convenção de Razor Pages da área
`Identity` (`Program.cs` linha 141: `app.MapRazorPages()`).

| Rota | Método | Origem | Acesso | O que faz |
|---|---|---|---|---|
| `/Identity/Account/Login` | GET | Local | Anônimo | Formulário de entrada. Limpa o cookie de esquema externo e preenche `ReturnUrl` com `/` quando não veio |
| `/Identity/Account/Login` | POST | Local (`Login.cshtml.cs` linha 116) | Anônimo | `PasswordSignInAsync` com `lockoutOnFailure: true`. Sucesso: `LocalRedirect(returnUrl)`. Exige 2FA: vai para `LoginWith2fa`. Bloqueado: vai para `Lockout`. Falha: "E-mail ou senha inválidos." |
| `/Identity/Account/Logout` | POST | Local (`Logout.cshtml.cs` linha 25) | Anônimo (`[AllowAnonymous]`) | `SignOutAsync`, encerra o cookie e volta para `/` ou para `returnUrl` local. Não tem GET: o botão "Sair" da navbar é um formulário POST |
| `/Identity/Account/AccessDenied` | GET | Local | Anônimo | Página de falta de permissão. Destino de `AccessDeniedPath` |
| `/Identity/Account/Register` | GET | Local (`Register.cshtml.cs`, `OnGet`) | Anônimo | Formulário de cadastro em português: e-mail, senha, confirmar senha |
| `/Identity/Account/Register` | POST | Local (`Register.cshtml.cs`, `OnPostAsync`) | Anônimo | Cria a conta com `EmailConfirmed = true`, entra autenticado e redireciona para `returnUrl` ou `/`. **Não atribui papel** |
| `/Identity/Account/RegisterConfirmation` | GET | Local (`RegisterConfirmation.cshtml.cs`) | Anônimo | Aviso "conta criada e você já está conectado". Sem `email` na query, redireciona para `Index`; com e-mail inexistente, devolve 404 |
| `/Identity/Account/ForgotPassword` | GET | Local (`ForgotPassword.cshtml.cs`, `OnGet`) | Anônimo | Pede o e-mail. Exibe aviso de que o sistema não envia e-mail |
| `/Identity/Account/ForgotPassword` | POST | Local (`ForgotPassword.cshtml.cs`, `OnPostAsync`) | Anônimo | Busca o e-mail. Com conta: registra `LogWarning` com o `UsuarioId`. Sem conta: registra `LogInformation` sem o e-mail digitado. **Nada é enviado.** Redireciona para `ForgotPasswordConfirmation` em qualquer caso |
| `/Identity/Account/ForgotPasswordConfirmation` | GET | Local | Anônimo | Aviso de pedido registrado, sem prometer e-mail |
| `/Identity/Account/ResetPassword` | GET | Local (`ResetPassword.cshtml.cs`, `OnGet`) | Anônimo | Recebe `code` na query, decodifica com `WebEncoders.Base64UrlDecode`. Sem código, mostra erro em português e não rejeita com erro técnico |
| `/Identity/Account/ResetPassword` | POST | Local (`ResetPassword.cshtml.cs`, `OnPostAsync`) | Anônimo | `ResetPasswordAsync` com o código e a senha nova. Sucesso e e-mail inexistente levam ao mesmo destino, para não revelar existência de conta |
| `/Identity/Account/ResetPasswordConfirmation` | GET | Local | Anônimo | Confirma a troca e oferece o link de entrada |
| `/Identity/Account/Lockout` | GET | **Pacote** (inglês) | Anônimo | Conta bloqueada. Destino do `RedirectToPage("./Lockout")` da linha 129 do `Login.cshtml.cs` |
| `/Identity/Account/LoginWith2fa` | GET e POST | **Pacote** (inglês) | Anônimo | Segunda etapa do login com código do autenticador |
| `/Identity/Account/LoginWithRecoveryCode` | GET e POST | **Pacote** (inglês) | Anônimo | Segunda etapa por código de recuperação |
| `/Identity/Account/ExternalLogin` | GET e POST | **Pacote** (inglês) | Anônimo | Login por provedor externo. Nenhum provedor está registrado |
| `/Identity/Account/ConfirmEmail` | GET | **Pacote** (inglês) | Anônimo | Confirma o e-mail a partir do `userId` e do `code`. Inalcançável no fluxo normal: o cadastro marca `EmailConfirmed = true` |
| `/Identity/Account/ConfirmEmailChange` | GET | **Pacote** (inglês) | Anônimo | Confirma troca de e-mail |
| `/Identity/Account/ResendEmailConfirmation` | GET e POST | **Pacote** (inglês) | Anônimo | Reenvia confirmação. Sem efeito prático: não há envio |
| `/Identity/Account/Manage` e subrotas | GET e POST | **Pacote** (inglês) | Autenticado | Gestão de conta: e-mail, senha, 2FA, dados pessoais, download e exclusão de dados |
| `/Identity/Account/Error` | GET | **Pacote** (inglês) | Anônimo | Erro genérico da área |

Complemento fora da área: o link "Sair" e o link "Entrar" estão em
`Views/Shared/_LoginPartial.cshtml`. Não existe link para cadastro na navbar; o único
caminho para `Register` é o link dentro da página de Login
(`Areas/Identity/Pages/Account/Login.cshtml` linha 38).

## 3. Configuração atual do Identity

FATO. Transcrição de `Program.cs` (arquivo de 05/12/2026 21:08:06). Transcrição literal
do texto, sem inventar opção que não está escrita.

### 3.1 Cultura

Linhas 19 a 21:

```csharp
var cultureInfo = new CultureInfo("pt-BR");
CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;
```

Serve para formato de data e número. **Não** traduz página do pacote.

### 3.2 Registro do Identity

Linhas 30 a 53. Nome do trecho original: "Configuração do Identity (Autenticação) -
esquema de cookie unico."

```csharp
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    // O projeto nao possui servico de e-mail; exigir conta confirmada travaria o cadastro.
    options.SignIn.RequireConfirmedAccount = false;

    // Politica de senha: ganho real vem do tamanho, nao de simbolos obrigatorios.
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredUniqueChars = 4;

    // Bloqueio por tentativas malsucedidas.
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<AppDbContext>();
```

| Item | Valor | Efeito prático |
|---|---|---|
| `RequireConfirmedAccount` | `false` | Conta nasce utilizável. Sem confirmação de e-mail. Justificativa no comentário: o projeto não tem serviço de e-mail |
| Tamanho mínimo | 8 | Senha com menos de 8 caracteres é recusada no cadastro |
| Dígito, minúscula, maiúscula | exigidos | Os três são obrigatórios |
| Não alfanumérico | não exigido | Símbolo é opcional |
| Caracteres únicos | 4 | Pelo menos quatro caracteres diferentes |
| Lockout para novos usuários | ligado | `AllowedForNewUsers = true` |
| Tentativas | 5 | Cinco falhas bloqueiam |
| Duração do bloqueio | 15 minutos | `DefaultLockoutTimeSpan` |
| Papéis | `IdentityRole` | Tabelas de papel criadas e em uso |
| Armazenamento | `AppDbContext` (EF Core, PostgreSQL) | Usuário e papel no banco relacional |

Observação: o `AddDefaultIdentity` registra o esquema de cookie `Identity.Application`. O
comentário nas linhas 27 e 28 registra que o `AddAuthentication`/`AddCookie` duplicado foi
removido, deixando o `ConfigureApplicationCookie` como dono único da configuração de
cookie. Isso confirma, no código, o fechamento da tarefa 0.3 do plano de execução e do
achado S-05 do diagnóstico.

### 3.3 Cookie de aplicação

Linhas 55 a 74:

```csharp
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";

    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;

    // Em desenvolvimento o acesso e por http://localhost e IP da rede interna.
    // Com Always o navegador nao devolveria o cookie em HTTP e o login quebraria.
    // Em producao o cookie exige HTTPS.
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;

    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});
```

| Opção | Valor | Efeito |
|---|---|---|
| `LoginPath` | `/Identity/Account/Login` | Destino do 302 quando falta autenticação |
| `AccessDeniedPath` | `/Identity/Account/AccessDenied` | Destino quando falta permissão |
| `Cookie.HttpOnly` | `true` | JavaScript da página não lê o cookie |
| `Cookie.SameSite` | `Lax` | Enviado em navegação de topo; atenua CSRF |
| `Cookie.SecurePolicy` | `SameAsRequest` em Development, `Always` fora dele | Em desenvolvimento funciona por HTTP; fora dele exige HTTPS |
| `ExpireTimeSpan` | 8 horas | Tempo de vida da sessão |
| `SlidingExpiration` | `true` | Renova a validade a cada uso |
| Nome do cookie | não definido no projeto | Herda o padrão `Identity.Application`. FATO observado em verificação registrada em `PLANO-EXECUCAO-2026-12-05.md`: `.AspNetCore.Identity.Application` |

Ponto de atenção operacional: em `Development`, `SameAsRequest` permite cookie por HTTP.
Isso é intencional e está justificado no comentário do código, mas significa que um
ambiente publicado em `http://0.0.0.0:5084` (prática descrita em `docs/PROJETO.md`) não
protege a sessão com TLS.

### 3.4 Políticas de autorização

Linhas 76 a 81, mais as constantes em `Models/Papeis.cs`:

```csharp
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Politicas.AdmTI, policy => policy.RequireRole(Papeis.AdmTI));
    options.AddPolicy(Politicas.GerirEventos, policy => policy.RequireRole(Papeis.GestoresDeEventos));
    options.AddPolicy(Politicas.Membros, policy => policy.RequireRole(Papeis.ComAcessoAMembros));
});
```

| Constante da política | Nome efetivo | Papéis aceitos | Uso observado |
|---|---|---|---|
| `Politicas.AdmTI` | `PoliticaAdmTI` | `AdmTI` | `Controllers/AdminController.cs` linha 11 |
| `Politicas.GerirEventos` | `PoliticaGerirEventos` | `AdmTI`, `GestorEventos`, `AdmDepartamento` | `Controllers/EventosController.cs` linhas 223 e 247 |
| `Politicas.Membros` | `PoliticaMembros` | `AdmTI`, `GestorEventos`, `AdmDepartamento`, `Membro` | `Controllers/AniversariantesController.cs` linha 10 |

Ponto de nomenclatura: a constante se chama `GerirEventos`, o valor é
`PoliticaGerirEventos` e o array de papéis correspondente em `Papeis.cs` se chama
`GestoresDeEventos`. Três nomes para o mesmo conceito. Não é defeito funcional, é
inconsistência de nomenclatura a registrar.

Papéis definidos em `Models/Papeis.cs`: `AdmTI`, `GestorEventos`, `AdmDepartamento` e
`Membro`.

### 3.5 Outras peças do fluxo

FATO, `Program.cs`:

- Linha 10: `AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true)`.
- Linhas 101 a 106: modo comando. Se `--criar-admin` estiver nos argumentos, o processo
  executa o comando e encerra **antes** de subir o servidor web e antes de rodar os seeds.
- Linhas 111 a 129: pipeline com `UseAuthentication` (linha 127) antes de
  `UseAuthorization` (linha 128). Ordem correta.
- Linhas 139 a 148: seeds de `DepartamentoSeeder`, `IdentidadeSeeder` e `VersiculosSeeder`
  no startup, dentro de `try`/`catch` que registra falha e não derruba o processo.

## 4. Fluxo de cadastro, passo a passo

Estado atual: cadastro **local, em português**, em `Areas/Identity/Pages/Account/Register`.
A versão do pacote não é mais usada.

### 4.1 O que acontece quando alguém cria conta

1. O visitante abre `/Identity/Account/Login` (local, em português).
2. Clica em "Registrar como novo usuário"
   (`Login.cshtml` linha 38). O link usa `asp-page="/Account/Register"` com
   `asp-area="Identity"` e repassa `returnUrl`.
3. Cai em `/Identity/Account/Register`, servida pelo arquivo local. Título "Criar conta";
   texto "Crie sua conta."; três campos: E-mail, Senha, Confirmar senha.
4. Validação de formulário, em português (`Register.cshtml.cs`, `InputModel`):
   - E-mail obrigatório e formato de e-mail. "Informe o e-mail." / "Informe um e-mail válido."
   - Senha obrigatória, entre 8 e 100 caracteres.
     "A senha deve ter no mínimo {2} e no máximo {1} caracteres."
   - Confirmação igual à senha. "A senha e a confirmação não conferem."
5. Validação de servidor com as regras do `IdentityOptions` da seção 3.2 (8 caracteres,
   dígito, maiúscula, minúscula, 4 caracteres distintos). FATO: a página traduz os
   códigos de erro do Identity para português numa tabela própria
   (`Register.cshtml.cs`, método `TraduzErroDeCriacao`), porque a mensagem padrão do
   Identity vem em inglês. Códigos tratados: `DuplicateUserName`, `DuplicateEmail`,
   `InvalidUserName`, `InvalidEmail`, `PasswordTooShort`, `PasswordRequiresDigit`,
   `PasswordRequiresUpper`, `PasswordRequiresLower`, `PasswordRequiresUniqueChars`,
   `PasswordRequiresNonAlphanumeric`, `UserAlreadyHasPassword`, `DefaultError`, além do
   caso genérico.
6. A conta é criada com `EmailConfirmed = true`. FATO, `Register.cshtml.cs`, antes do
   `CreateAsync`, com comentário explicitando o motivo: o projeto não envia e-mail, então
   a conta já nasce confirmada.
7. **Nenhum papel é atribuído.** FATO, com três evidências:
   - `Register.cshtml.cs` não chama `AddToRoleAsync` em nenhum ponto.
   - O comentário do próprio arquivo diz: "Nao atribui papel. A conta nasce sem papel e o
     AdmTI define depois em /Admin (AdminController.SalvarUsuario)."
   - Em todo o código, as únicas atribuições de papel estão em
     `AdminController.SalvarUsuario` (linhas 102 a 111), em `AdminInicialService` e em
     `IdentidadeSeeder`.
8. Como `RequireConfirmedAccount = false`, a página faz `SignInAsync(user, isPersistent:
   false)` logo após criar. O usuário sai do cadastro **já autenticado**.
9. Redirecionamento: `LocalRedirect(returnUrl)`, com `returnUrl` já normalizado para
   `Url.Content("~/")` quando não veio. Ou seja: volta para a página de origem protegida
   que o levou ao login, ou para a home.
10. Log: "Nova conta criada pelo cadastro publico, sem papel atribuido." Em caso de falha,
    o código do erro é registrado, não a senha.

### 4.2 O que o usuário recém-criado consegue fazer

| Ação | Conta recém-criada (sem papel) |
|---|---|
| Home, calendário, próximos eventos, versículo | Sim |
| Ver aniversariantes (`/Aniversariantes`) | Não. `PoliticaMembros` exige `Membro` ou acima; recebe 302 para o Login |
| Criar evento (`/Eventos/Create`) | Não. `PoliticaGerirEventos` |
| `/Admin` | Não. `PoliticaAdmTI` |
| Sair | Sim. Botão "Sair" da navbar, POST para `/Identity/Account/Logout` |
| Gerenciar a própria conta (`/Identity/Account/Manage`) | Tecnicamente sim, pois está autenticado. Mas a área é a do pacote e está em inglês |

FATO, e é a lacuna mais visível do fluxo: a conta recém-criada fica em um estado em que
o usuário não vê nenhuma tela adicional específica e não recebe aviso de que depende de um
administrador para liberar acesso. A tela `RegisterConfirmation` existe e é local, mas o
cadastro **não redireciona para ela** - vai direto para `returnUrl` ou `/`. Ela só aparece
se alguém abrir a rota manualmente com `?email=`.

### 4.3 Como a conta deixa de ser "sem papel"

Só de duas maneiras:

1. Um `AdmTI` entra em `/Admin` e atribui papel em `SalvarUsuario`.
2. Alguém com acesso ao servidor roda `--criar-admin` (seção 6), que concede `AdmTI`.

Não existe fila de aprovação, notificação por e-mail, nem campo de status de cadastro.
E, hoje, ninguém recebe aviso de que foi aprovado ou negado.

## 5. Fluxo de recuperação de senha

### 5.1 O projeto tem serviço de e-mail?

**Não.** FATO, verificado em cinco pontos:

1. `IBNB.csproj` não referencia nenhum pacote de envio (`SendGrid`, `MailKit`,
   `FluentEmail`, nada equivalente).
2. Não existe classe que implemente `Microsoft.AspNetCore.Identity.UI.Services.IEmailSender`.
   A busca por `IEmailSender` no repositório só encontra o `using` herdado do template em
   `Login.cshtml.cs` linha 12, que não é usado.
3. Não há `builder.Services.AddTransient<IEmailSender, ...>` em `Program.cs`.
4. Não há configuração de SMTP em `appsettings.json` nem nos user-secrets. As chaves de
   `appsettings.json` são apenas `Logging`, `AllowedHosts` (valor `*`) e
   `ConnectionStrings.DefaultConnection` (vazia no arquivo). O user-secrets guarda uma
   única chave: `ConnectionStrings:DefaultConnection`.
5. A página `ForgotPassword` local confirma isso no próprio texto de tela: "Este sistema
   ainda não envia e-mail. O pedido de redefinição não chega até você: a troca de senha
   precisa ser feita por um administrador."

### 5.2 O que acontece hoje quando alguém esquece a senha

Sem rodeio: **o usuário que esquece a senha continua sem conseguir entrar sozinho.** O
projeto parou de mentir sobre isso, o que é uma melhora real, mas não criou a saída. A
saída anunciada na tela - "peça a um administrador" - **não existe**: não há função de
redefinição de senha para o administrador.

O que acontece concretamente:

1. Em `/Identity/Account/Login` o usuário clica em "Esqueceu a senha?"
   (`Login.cshtml` linha 37, `id="forgot-password"`).
2. Abre `/Identity/Account/ForgotPassword` (local, em português), com um aviso amarelo de
   que o sistema não envia e-mail e que a troca precisa ser feita por um administrador.
3. O usuário digita o e-mail e envia.
4. O `OnPostAsync` busca a conta:
   - Conta existe: registra `LogWarning` com o `UsuarioId` e com o texto "Nao ha servico de
     e-mail configurado; o administrador precisa redefinir a senha do usuário".
   - Conta não existe: registra `LogInformation` sem o e-mail digitado, para não criar
     rastro de dado pessoal de quem nem tem conta.
5. **Nada é enviado.** Nenhum e-mail sai, porque não existe serviço de envio.
6. A tela vai para `ForgotPasswordConfirmation`: "Se existir uma conta com esse e-mail, o
   pedido de redefinição foi registrado." e "Este sistema ainda não envia e-mail. A senha
   não será alterada sozinha: peça a um administrador para redefini-la."
7. O pedido fica registrado **apenas em log**. Não há fila, painel nem lista de pedidos
   pendentes para o administrador ver.
8. Portanto o pedido morre ali, a menos que alguém leia o log do servidor.

O elo quebrado, e é ele que precisa de decisão: **o texto promete uma ação do
administrador que o sistema não permite executar.**

- `AdminController` tem duas actions: `Index` e `SalvarUsuario`. Nenhuma redefine senha.
- O único caminho que gera um link de redefinição válido para
  `/Identity/Account/ResetPassword` seria alguém chamando `GeneratePasswordResetTokenAsync`
  e montando a URL com `code` em Base64Url. Não existe tela, comando nem script que faça
  isso. O comentário do `ResetPassword.cshtml.cs` descreve exatamente esse cenário - "esse
  codigo so chega por um link gerado manualmente por um administrador" - e a ferramenta
  para gerar o link não foi criada.
- O comando `--criar-admin` também não resolve: quando o usuário já existe, ele só concede
  papel e **não altera a senha** (seção 6.4).
- `/Identity/Account/Manage/ChangePassword` (do pacote) existe, mas exige estar
  autenticado - inútil para quem perdeu a senha.

Resumo do estado: a tela de recuperação funciona, é honesta sobre não enviar e-mail e
registra o pedido. A ação que ela promete (administrador redefine a senha) não está
implementada. Sem ela, quem esquece a senha depende de intervenção no banco de dados.

### 5.3 O que a tela de redefinição faz

FATO, `ResetPassword.cshtml.cs`:

- `OnGet(code)`: sem código, mostra "O link de redefinição é inválido ou está incompleto.
  Peça um novo link a um administrador." em vez de erro técnico em inglês.
- `OnPostAsync`: `ResetPasswordAsync` com o código e a senha nova. Os erros do Identity são
  traduzidos por tabela própria (`TraduzErroDeSenha`), incluindo `InvalidToken` ->
  "O link de redefinição é inválido ou expirou. Peça um novo link a um administrador."
- E-mail inexistente e sucesso levam ao mesmo destino, para não revelar existência de
  conta.

A página está correta tecnicamente e é inalcançável na prática, porque o código nunca é
gerado.

### 5.4 Opções para fechar a lacuna

Nenhuma executada. Dependem de autorização.

| Opção | Custo | Efeito |
|---|---|---|
| Gerar o link de redefinição por comando de console (reaproveitando o padrão do `--criar-admin`) | P | Fecha o ciclo com o `ResetPassword` que já existe. O administrador gera o link, entrega em mão ou por WhatsApp. Não exige serviço de e-mail |
| Redefinição de senha pelo `AdmTI` em `/Admin` | M | Resolve em tela, exige senha temporária e troca no primeiro login |
| Serviço de e-mail real (SMTP ou provedor) | M | `ForgotPassword` passa a funcionar de ponta a ponta, sem intervenção humana |
| Publicar contato de quem resolve no rodapé | P | Honesto e barato. O rodapé hoje não tem telefone nem e-mail |
| Remover o link "Esqueceu a senha?" | P | Para de prometer, mas deixa o usuário sem nenhuma pista |

Recomendação do Arquivista: as duas linhas de custo P em conjunto - comando que gera o
link e contato no rodapé - resolvem o problema por completo sem depender de e-mail. É a
menor intervenção que tira o usuário do beco.

### 5.5 Observação sobre bloqueio por tentativas

FATO: com `MaxFailedAccessAttempts = 5` e 15 minutos de bloqueio, quem erra a senha cinco
vezes é mandado para `/Identity/Account/Lockout`, que **ainda é a página do pacote, em
inglês**. Ela não oferece saída de recuperação, o que reencontra a lacuna da seção 5.2.

## 6. Comando de administrador inicial (`--criar-admin`)

### 6.1 O que é

FATO: modo de console do projeto, em `Comandos/ComandoCriarAdmin.cs` (argumento na linha
18) e `Models/Services/AdminInicialService.cs` (5.913 bytes). Chamado de `Program.cs`
linhas 101 a 106, **antes** de subir o servidor web e antes dos seeds. Quando o comando
roda, a aplicação não sobe: executa, devolve código de saída e encerra.

### 6.2 Por que existe

- Fecha o achado H-003 / item 0.2a do plano de execução: o primeiro `AdmTI` não depende
  mais de senha gravada em configuração.
- Resolve o problema descrito em `docs/DIAGNOSTICO-2026-12-05.md` seção 4 ("nenhum `AdmTI`
  é criado, porque `SeedAdmin:Email` e `SeedAdmin:Password` não estão configurados"). Sem
  `AdmTI`, ninguém atribui `Membro` e `/Aniversariantes` fica inalcançável.
- Diferente do `IdentidadeSeeder`, este serviço **não** re-concede papel em cada boot.
  Consequência: revogar `AdmTI` pelo `/Admin` sobrevive a reinício. É a metade boa da
  resposta ao achado S-02. A metade pendente é a tarefa 0.2b (seção 7.3).

### 6.3 Como usar

FATO, extraído dos textos do próprio comando.

Com senha digitada no console, sem eco:

```powershell
cd C:\Projeto\IBNB
dotnet run -- --criar-admin seu.email@dominio.org
```

Com a senha em variável de ambiente, para máquina sem terminal interativo:

```powershell
$env:IBNB_ADMIN_SENHA="senha-forte-aqui"
dotnet run -- --criar-admin seu.email@dominio.org
```

A confirmação opcional é `IBNB_ADMIN_SENHA_CONFIRMACAO`; os dois valores precisam ser
iguais, senão o comando recusa.

Conceder `AdmTI` a quem já existe, sem tocar na senha: deixar a senha vazia e confirmar
com "s" quando o comando perguntar.

### 6.4 O que faz, em ordem

1. Lê o e-mail do argumento depois de `--criar-admin`, ou da forma `--criar-admin=email`.
   Sem argumento, pergunta no console.
2. Valida que o e-mail contém arroba (`AdminInicialService`, checagem com `Contains('@')`).
3. Garante que o papel `AdmTI` existe; cria se não existir.
4. Procura o usuário por e-mail.
   - Não existe: cria com `UserName = Email`, `EmailConfirmed = true` e a senha informada.
     Passa pelas mesmas regras de senha do `UserManager`.
   - Já existe: reaproveita e **não altera a senha**.
5. Concede `AdmTI` se ainda não estiver presente.
6. Imprime resultado: e-mail, se o usuário foi criado ou reaproveitado, se o papel foi
   concedido agora, e a lista final de papéis.
7. Se a conta nasceu agora com senha digitada no console, avisa para trocar no primeiro
   login.

Códigos de saída: `0` sucesso, `1` falha de criação/papel, `2` e-mail ausente, `3` nada
foi alterado.

### 6.5 O que o comando nunca faz

- Não aceita senha por argumento. Motivo no código: argumento aparece na lista de
  processos e no histórico do shell.
- Não escreve senha em arquivo.
- Com entrada redirecionada, recusa ler senha sem eco e pede a variável de ambiente.
- Não roda em produção por acidente: precisa ser chamado de propósito.
- Não troca a senha de conta existente.

### 6.6 O que continua existindo em paralelo

FATO: `Models/Services/IdentidadeSeeder.cs` (linhas 33 a 68) ainda implementa o caminho
antigo. Lê `SeedAdmin:Email` e `SeedAdmin:Password`, cria o administrador nesse boot e
**re-concede `AdmTI` a cada inicialização**.

- Hoje está inerte: nenhuma das duas chaves existe em `appsettings.json`, em
  `appsettings.Development.json` nem nos user-secrets.
- O risco é latente: se alguém configurar as duas chaves, o comportamento antigo volta
  inteiro, inclusive a reconcessão automática.

O comando `--criar-admin` **substitui** esse seed na prática, mas o código do seed não foi
removido. Coerente com o plano - a tarefa 0.2b está marcada "AGUARDANDO - diff pronto, não
aplicado".

## 7. Lacunas conhecidas

### 7.1 O que ainda está em inglês

| Item | Origem | Situação |
|---|---|---|
| `Account/Lockout` | Pacote | Inglês. Alcançável por qualquer usuário que erre a senha 5 vezes |
| `Account/LoginWith2fa` e `LoginWithRecoveryCode` | Pacote | Inglês |
| `Account/ExternalLogin` | Pacote | Inglês |
| `Account/ConfirmEmail`, `ConfirmEmailChange`, `ResendEmailConfirmation` | Pacote | Inglês. Inalcançáveis no fluxo normal |
| Área `Account/Manage` inteira (17 arquivos) | Pacote | Inglês. Alcançável por qualquer usuário autenticado que digite a URL |
| `Areas/Identity/Pages/Error` | Pacote | Inglês |
| `Account/_StatusMessage` | Pacote | Inglês |
| Log do `Login.cshtml.cs` | Local | "User logged in." e "User account locked out." em inglês. Sem impacto para o usuário final |
| Comentários do `Login.cshtml.cs` | Local | Herdados do template, em inglês |

Traduzido nesta rodada: `Register`, `RegisterConfirmation`, `ForgotPassword`,
`ForgotPasswordConfirmation`, `ResetPassword`, `ResetPasswordConfirmation`, além de
`Login`, `Logout` e `AccessDenied`. Em todas, as mensagens de erro do Identity são
traduzidas por tabela própria no code-behind.

### 7.2 O que não foi implementado

| ID | Item |
|---|---|
| L-01 | **Serviço de e-mail.** Sem ele, nada de confirmação de conta e nada de recuperação automática de senha |
| L-02 | **Ação de administrador para redefinir senha.** A tela `ForgotPassword` manda pedir ao administrador; o administrador não tem como. Todos os usuários criados pela página local nascem com `EmailConfirmed = true`. FATO, `Register.cshtml.cs`, atribuição explícita antes do `CreateAsync`, com comentário justificando (sem e-mail, a conta já nasce confirmada). Efeito colateral: `ConfirmEmail` e `ResendEmailConfirmation` do pacote nunca são acionadas. Contas criadas por outro caminho (`IdentidadeSeeder`) também marcam `true` |
| L-03 | Autenticação de dois fatores. As telas do pacote existem, nada no projeto liga 2FA |
| L-04 | Login por provedor externo. `ExternalLogin` é do pacote; nenhum provedor registrado |
| L-05 | Tela em português para conta sem papel explicando o próximo passo |
| L-06 | Registro de auditoria de login, logout, falha de senha e mudança de papel (achado S-12) |
| L-07 | Rate limit no cadastro e no login (achado S-13) |
| L-08 | Fila ou painel de pedidos de redefinição. Hoje o pedido só existe em log |
| L-09 | Rótulo de "senha temporária" ou troca obrigatória no primeiro acesso |
| L-10 | `RegisterConfirmation` é local e funcional, mas o cadastro não redireciona para ela. A tela só aparece por acesso manual com `?email=` |

### 7.3 Riscos e pendências que tocam este fluxo

| Item | Descrição | Origem |
|---|---|---|
| 0.2b | `IdentidadeSeeder` ainda re-concede `AdmTI` a cada startup se `SeedAdmin` estiver configurado | `PLANO-EXECUCAO-2026-12-05.md` |
| P-07b | Política de senha nova não invalida senha antiga curta. Quem tem senha de 6 caracteres continua entrando | `PLANO-EXECUCAO-2026-12-05.md` |
| P-08b | `Register` em inglês - **fechado em 05/12 às 21:16:14** com a página local em português | `PLANO-EXECUCAO-2026-12-05.md` |
| P-10b | Existem os usuários `admin@ibnb.local` (papel `Membro`) e `membro.teste@ibnb.local` (papel `AdmDepartamento`). Nenhum `AdmTI` | `PLANO-EXECUCAO-2026-12-05.md` |
| S-12 | Sem trilha de auditoria para login e alteração de papel | `DIAGNOSTICO-2026-12-05.md` |
| S-13 / S-14 | Autocadastro aberto sem rate limit; GET da home grava no banco | `DIAGNOSTICO-2026-12-05.md` |
| D-06 | Cadastro público continua aberto. Se continuar, decidir confirmação de e-mail | `PLANO-EXECUCAO-2026-12-05.md` |
| REG-01 | Recuperação de senha sem saída: o administrador não consegue redefinir. **Não tem ID em nenhum documento anterior**; sugestão de abertura (seção 9.3) | Este documento |

### 7.4 O que depende de decisão de negócio

1. Como o administrador redefine a senha de alguém? Comando que gera link, tela em
   `/Admin`, ou serviço de e-mail? (seção 5.4). Sem decisão, o usuário continua sem saída.
2. Cadastro público continua aberto? Se sim, aceita conta sem papel parada por tempo
   indeterminado esperando liberação?
3. Quem aprova e em quanto tempo libera o papel `Membro` de quem se cadastra? Hoje não há
   fila nem prazo. Isso não é código: é compromisso com a igreja.
4. O usuário sem papel deve ver alguma tela que explique isso? Se sim, qual texto?
5. Confirmação de e-mail entra ou não? Depende do item 1.
6. Tempo de sessão de 8 horas com renovação por uso é aceitável na igreja, onde o acesso
   pode ser por máquina compartilhada?
7. A área `Manage` do pacote, em inglês, deve ficar acessível? Se não, precisa bloqueio ou
   tradução.

## 8. Divergências entre a documentação anterior e o código

FATO. Cada divergência com o arquivo onde está escrito o que diverge.

| # | Onde está escrito | O que diz | O que o código mostra |
|---|---|---|---|
| DV-01 | `docs/PROJETO.md` seção 1 | "não existem roles efetivas nem edição/exclusão de eventos pela interface" | Falso. Quatro papéis em `Models/Papeis.cs`, três políticas em `Program.cs` linhas 76 a 81, `[Authorize(Policy=...)]` em três controllers |
| DV-02 | `docs/PROJETO.md` seção 7, "Autenticação e administração" | "`SeedAdmin:Email` e `SeedAdmin:Password` criam o primeiro `AdmTI`" como funcionalidade atual | O caminho existe no `IdentidadeSeeder`, mas não é o caminho de operação: o comando `--criar-admin`, de 05/12, não é citado no documento |
| DV-03 | `docs/PROJETO.md` seção 6, "IdentidadeSeeder" | Descreve só o seed por `SeedAdmin` | Omite que a reconcessão de papel a cada boot está em retirada (tarefa 0.2b) e omite o `AdminInicialService` |
| DV-04 | `docs/PROJETO.md` seção 7 | "sem confirmação de e-mail" | Correto, mas incompleto: não diz que o cadastro local marca `EmailConfirmed = true` explicitamente (`Register.cshtml.cs`) e que, por isso, `ConfirmEmail` e `ResendEmailConfirmation` são páginas mortas do pacote |
| DV-05 | `docs/PROJETO.md` seção 3, "Estrutura de pastas" | Não cita `Areas/` nem `Comandos/` | `Areas/Identity/Pages/Account/` e `Comandos/` existem no disco |
| DV-06 | `docs/PROJETO.md` seção 9, "Dívidas técnicas" | "Não há rate limit, política de senha forte ou confirmação de e-mail" | Política de senha forte **foi implementada** em 05/12 (`Program.cs` linhas 35 a 40). Afirmação desatualizada |
| DV-07 | `README.md`, "Estado atual" | "funciona... login/registro" | Cadastro funciona e está em português desde 05/12 21:16, mas a conta nasce sem papel e sem aviso. "Funciona" continua sendo meia verdade |
| DV-08 | `README.md`, "Documentação" | Lista dois documentos | `docs/` tem quatro documentos anteriores a este: `PROJETO.md`, `REGRAS-DE-NEGOCIO.md`, `DIAGNOSTICO-2026-12-05.md`, `PLANO-EXECUCAO-2026-12-05.md` |
| DV-09 | `docs/DIAGNOSTICO-2026-12-05.md` seção 4, "Identity e login" | "os links de 'Registrar como novo usuário' e 'Esqueceu a senha?' apontam para páginas que não existem no disco" e "O link do Login usa caminho relativo e não chega na página" | Desatualizado em duas camadas. Primeiro, `Login.cshtml` linhas 37 e 38 usam `asp-page` com `asp-area`, que é Tag Helper, não caminho relativo. Segundo, as páginas existem: `ForgotPassword` desde 21:16:28 e `Register` desde 21:16:14, ambas locais |
| DV-10 | `docs/DIAGNOSTICO-2026-12-05.md` seção 4 | "O logout é um POST para `/Identity/Account/Logout`, página também inexistente" | Desatualizado. `Logout.cshtml` e `Logout.cshtml.cs` existem desde 05/12 20:26 |
| DV-11 | `docs/DIAGNOSTICO-2026-12-05.md` seção 6, S-03 | "senha mínima de 6 caracteres sem exigência de símbolo, `lockoutOnFailure: false` explícito" | Corrigido no código: mínimo 8, com complexidade, `lockoutOnFailure: true` (`Login.cshtml.cs` linha 116) |
| DV-12 | `docs/DIAGNOSTICO-2026-12-05.md` seção 6, S-05 | "Dois esquemas de cookie concorrentes... sem `ConfigureApplicationCookie`" | Corrigido. `ConfigureApplicationCookie` existe, `Program.cs` linhas 55 a 74, e o `AddAuthentication`/`AddCookie` foi removido (comentário nas linhas 27 e 28) |
| DV-13 | `docs/REGRAS-DE-NEGOCIO.md` seção 1 | "As policies ... estão aplicadas. O cadastro público continua aberto e o novo usuário nasce sem role" | Correto e coerente com o código. Registrado para mostrar que foi conferido, não presumido |
| DV-14 | `docs/REGRAS-DE-NEGOCIO.md` seção 5 | "visíveis apenas para `Membro` ou acima" versus "apenas para autenticados" em outros trechos | `PoliticaMembros` exige um dos quatro papéis. Usuário autenticado **sem papel** não vê. A redação "autenticados" está errada; a certa é "`Membro` ou acima" |
| DV-15 | `docs/PROJETO.md` seção 10 e `docs/REGRAS-DE-NEGOCIO.md` cabeçalho | Última atualização 24/11/2026 | Há trabalho de 05/12 registrado apenas em `DIAGNOSTICO` e `PLANO` |
| DV-16 | `docs/PLANO-EXECUCAO-2026-12-05.md`, pendência P-08b | "`Areas/Identity/Pages/Account/Register.cshtml` (página de cadastro) ainda exibe mensagens em inglês" | Fechado. A página local em português existe desde 05/12 21:16:14, com mensagens de validação e erros do Identity traduzidos |

Nenhuma dessas divergências foi corrigida nesta rodada. A seção 9 lista o que precisa
mudar e fica aguardando autorização do Gestor.

## 9. O que deve mudar em `docs/PROJETO.md` e `README.md`

Nada foi alterado nesta rodada. Lista para autorização.

### 9.1 `docs/PROJETO.md`

| Item | Seção atual | Mudança proposta |
|---|---|---|
| P-1 | Seção 1, "Visão geral" | Trocar "não existem roles efetivas" pela descrição real: quatro papéis e três políticas aplicadas; o que falta é edição/exclusão de evento e CRUD de departamentos |
| P-2 | Seção 3, "Estrutura de pastas" | Incluir `Areas/Identity/Pages/Account/` (19 arquivos) e `Comandos/`. Corrigir a posição de `Migrations/`: no disco é pasta irmã de `Data/`, não subpasta |
| P-3 | Seção 6, "Serviços" | Incluir `AdminInicialService` e `ComandoCriarAdmin`, com o texto "substitui o seed por senha de configuração" |
| P-4 | Seção 6, "IdentidadeSeeder" | Registrar que a reconcessão de `AdmTI` a cada boot está pendente de remoção (tarefa 0.2b) e que `SeedAdmin` não está configurado |
| P-5 | Seção 7, "Autenticação e administração" | Reescrever com o estado de 05/12: política de senha de 8 caracteres com complexidade, lockout de 5 tentativas por 15 minutos, cookie de 8 horas com renovação, `RequireConfirmedAccount = false`, `--criar-admin` como caminho de administrador inicial, páginas de identidade locais em português. Link para `FLUXO-DE-IDENTIDADE.md` |
| P-6 | Seção 9, "Dívidas técnicas" | Remover "política de senha forte" da lista de faltas. Adicionar "recuperação de senha sem saída: o administrador não tem como redefinir" e "área de gestão de conta e tela de bloqueio ainda em inglês" |
| P-7 | Cabeçalho | Atualizar data de última atualização para 05/12/2026 e passar a atualizar no mesmo commit da mudança |
| P-8 | Novo na seção 1 ou 7 | Um parágrafo curto "Fluxo de identidade" apontando para este documento |

### 9.2 `README.md`

| Item | Seção atual | Mudança proposta |
|---|---|---|
| R-1 | "Documentação" | Incluir `FLUXO-DE-IDENTIDADE.md`, `DIAGNOSTICO-2026-12-05.md` e `PLANO-EXECUCAO-2026-12-05.md` na lista |
| R-2 | "Estado atual", "Funciona" | Trocar "login/registro" por "login, logout, cadastro, recuperação de senha e acesso negado em português" |
| R-3 | "Estado atual", "Pendente" | Acrescentar: serviço de e-mail; redefinição de senha pelo administrador; área de gestão de conta em português; tela para conta aguardando papel |
| R-4 | Novo bloco "Primeiro administrador" | Documentar `dotnet run -- --criar-admin email`, com variável `IBNB_ADMIN_SENHA`, e dizer que `SeedAdmin` não é mais o caminho |
| R-5 | "Rodando localmente" | Acrescentar o passo do primeiro administrador depois das migrations, antes do "acesse o site" |
| R-6 | "Estrutura rápida" | Incluir `Areas/` e `Comandos/` |

### 9.3 Também precisa de ajuste, fora do escopo deste pedido

- `docs/DIAGNOSTICO-2026-12-05.md`: DV-09, DV-10, DV-11 e DV-12. Recomendação: não
  reescrever um documento datado; acrescentar nota no cabeçalho dizendo que os itens de
  Identity foram corrigidos em 05/12 e apontando para este documento. Quem decide é o
  Gestor.
- `docs/REGRAS-DE-NEGOCIO.md` seção 5: DV-14, unificar "autenticados" e "`Membro` ou
  acima". É o item 6.2 do plano de execução, tarefa do Arquivista, sem autorização ainda.
- `docs/PLANO-EXECUCAO-2026-12-05.md`: abrir o ID REG-01 para recuperação de senha e
  marcar P-08b como fechado. Sugestão de redação: "REG-01 Recuperação de senha sem saída:
  a tela manda pedir ao administrador, o administrador não tem como redefinir. Dono a
  definir. Esforço P na opção de comando gerador de link".
- `docs/PROJETO.md` seção 3: a seção 3.1 "Camadas alvo" descreve `Domain/`, `Application/`
  e `Infrastructure/`, que não existem no disco. O diagnóstico já registra isso. Recomendo
  não mexer antes da autorização, para não misturar escopo.

## 10. O que ainda falta neste fluxo

Lista curta do que precisa ser fechado, em ordem de impacto para quem usa o site.

1. Redefinição de senha pelo administrador. É o único item que hoje deixa uma pessoa
   trancada fora do sistema, sem saída. Depende de decisão de negócio (seção 7.4, item 1).
2. Aviso para conta sem papel. A pessoa se cadastra, entra, e não sabe que precisa de
   liberação.
3. Traduzir `Lockout`, que é alcançável por erro de senha e está em inglês.
4. Decidir o destino da área `Manage` do pacote: traduzir ou bloquear.
5. Fechar a tarefa 0.2b e remover o caminho `SeedAdmin` do `IdentidadeSeeder`.
6. Revisar este documento depois de cada rodada que mexer em `Areas/Identity/`.

Regra para quem atualizar: não descrever página que não está no disco. Se não conseguiu
verificar, escrever "não verificado" e dizer o motivo. Anotar o horário da leitura no
cabeçalho, como este documento faz.

## 11. Resumo executivo

- O projeto tem **19 arquivos locais** em `Areas/Identity/Pages/Account/`, todos em
  português, cobrindo entrar, sair, cadastrar, pedir redefinição de senha, definir senha
  nova e acesso negado.
- Continuam vindo do pacote `Microsoft.AspNetCore.Identity.UI` 10.0.13, em inglês:
  `Lockout`, `LoginWith2fa`, `LoginWithRecoveryCode`, `ExternalLogin`, `ConfirmEmail`,
  `ConfirmEmailChange`, `ResendEmailConfirmation`, `_StatusMessage`, `Error` e toda a área
  `Account/Manage`.
- Senha: mínimo 8 caracteres, com dígito, maiúscula, minúscula e 4 distintos. Símbolo
  opcional.
- Bloqueio: 5 tentativas, 15 minutos.
- `RequireConfirmedAccount = false`. O cadastro local ainda marca `EmailConfirmed = true`
  na mão.
- Cookie: `HttpOnly`, `SameSite=Lax`, `SecurePolicy` condicional por ambiente, 8 horas com
  renovação.
- Cadastro cria usuário **sem papel**, já autenticado, e redireciona para `returnUrl` ou
  `/`. Nenhum aviso de que depende de liberação.
- Recuperação de senha: a tela é honesta e não promete e-mail, mas **não há saída**. O
  pedido vai para o log, e a ação que a tela pede ao administrador não existe no sistema.
  Quem esquece a senha depende de intervenção manual no banco.
- O primeiro administrador é criado por `--criar-admin`, com senha por console sem eco ou
  variável de ambiente. O seed por `SeedAdmin` continua no código, inerte, com
  reconcessão de papel a cada boot a ser removida na tarefa 0.2b.
