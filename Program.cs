using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using IBNB.Comandos;
using IBNB.Data; 
using IBNB.Models;
using IBNB.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Globalization;
using System.Threading.RateLimiting;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

//Traduzir interface para pt-BR
var cultureInfo = new CultureInfo("pt-BR");
CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

// Configuração do Banco de Dados
builder.Services.AddDbContext<AppDbContext>(options => 
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Data Protection (H-046): o anel de chaves que cifra o cookie de autenticacao,
// o token de antiforgery e, quando o reset for ligado, o token de redefinicao.
// Sem configuracao explicita o framework usa o nome da pasta do conteudo como
// "application name" e guarda a chave no perfil de quem roda o processo: mudar a
// pasta do deploy invalida todo cookie e todo token.
//
//   1. SetApplicationName fixo e o que faz o anel sobreviver a troca de pasta.
//      ATENCAO: mudar o nome muda a finalidade da chave e desloga todo mundo -
//      por isso ele vem da configuracao, para quem ja tem sessao em producao
//      optar pelo nome antigo.
//   2. PersistKeysToFileSystem em pasta configuravel (DataProtection:ChavesEm ou
//      a variavel de ambiente equivalente, DataProtection__ChavesEm). Sem
//      configuracao, a chave fica no cofre padrao do perfil: e o comportamento
//      anterior, mantido como fallback para nao quebrar o desenvolvimento.
// Nao ha ProtectKeysWith* aqui de proposito: ProtectKeysWithDpapi amarra o cofre
// ao usuario Windows que roda o processo e falha ao subir quando o perfil nao
// carrega; envelopar a chave exige certificado e e item de ambiente (H-046,
// junto de H-002/H-003), com janela de manutencao.
var pastaDeChaves = builder.Configuration["DataProtection:ChavesEm"];
var anelDeChaves = builder.Services.AddDataProtection()
    .SetApplicationName(builder.Configuration["DataProtection:NomeDaAplicacao"] ?? "IBNB");

if (!string.IsNullOrWhiteSpace(pastaDeChaves))
{
    var pastaResolvida = Path.GetFullPath(pastaDeChaves);
    Directory.CreateDirectory(pastaResolvida);
    anelDeChaves.PersistKeysToFileSystem(new DirectoryInfo(pastaResolvida));
}

// Configuração do Identity (Autenticação) - esquema de cookie unico.
// O AddAuthentication/AddCookie duplicado foi removido: Identity ja registra
// o esquema Application e o ConfigureApplicationCookie abaixo e o unico dono dele.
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

    // Duracao da sessao, em duas medidas diferentes:
    //
    //   ExpireTimeSpan      -> quem NAO marcou "lembrar de mim". 24 horas. E a
    //                          medida do cookie de sessao, que morre quando o
    //                          navegador fecha; o prazo existe para o caso de o
    //                          navegador ficar aberto por dias e a sessao nunca
    //                          ser encerrada.
    //   ExpireTimeSpan do "lembrar" -> configurado adiante, em
    //                          RememberMeExpiration (7 dias). Sobrevive ao
    //                          fechamento do navegador.
    options.ExpireTimeSpan = TimeSpan.FromHours(24);

    // Renovacao automatica DESLIGADA de proposito.
    //
    // Com SlidingExpiration ligado, cada acesso empurra o prazo para frente e a
    // sessao de 24 horas nunca vence na pratica: quem abre o site uma vez por dia
    // fica conectado para sempre. Aqui o prazo e a data de validade, nao um
    // contador que volta a zero - e o que o usuario pediu ao escolher 24 horas.
    //
    // Consequencia esperada: passou o prazo, precisa entrar de novo, ainda que o
    // navegador tenha ficado aberto. Quem quer mais conforto marca "lembrar de
    // mim", que vale 7 dias.
    options.SlidingExpiration = false;

    // Prazo proprio de quem marcou "lembrar de mim": 7 dias, contados do login.
    //
    // Sem este ajuste o "lembrar" herdaria o ExpireTimeSpan de 24 horas e nao
    // passaria de um dia, porque o Identity usa o ExpireTimeSpan para os dois
    // casos. A renovacao deslizante continua desligada, entao sao 7 dias de
    // validade, e nao 7 dias ociosos contados do ultimo acesso.
    //
    // O ajuste e feito no evento de sign-in porque esta e a unica saida: o
    // isPersistent do PasswordSignInAsync decide SE o cookie sobrevive ao
    // fechamento do navegador, e a data de validade vem daqui.
    options.Events.OnSigningIn = contexto =>
    {
        if (contexto.Properties.IsPersistent)
        {
            contexto.Properties.ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7);
            contexto.Properties.AllowRefresh = false;
        }

        return Task.CompletedTask;
    };
});

builder.Services.AddAuthorization(options =>
{
    // Tres papeis apenas. O poder de departamento NAO vem de papel: vem da marca
    // VinculoDepartamento.EhAdministrador, conferida na action (ver
    // ServicoDeDepartamentos). A policy de eventos so responde "e gente da
    // igreja?"; o DEPARTAMENTO de cada evento e decidido depois, com o vinculo.
    options.AddPolicy(Politicas.AdmTI, policy => policy.RequireRole(Papeis.AdmTI));
    options.AddPolicy(Politicas.GerirEventos, policy => policy.RequireRole(Papeis.ComAcessoAEventos));
    options.AddPolicy(Politicas.Membros, policy => policy.RequireRole(Papeis.ComAcessoAMembros));
});

// Serviços MVC e Razor Pages
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages(); // Necessário para as telas de Login/Registro do Identity

builder.Services.AddMemoryCache();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddScoped<VersiculoDoDiaService>();
builder.Services.AddScoped<VersiculosSeeder>();
builder.Services.AddScoped<DepartamentoSeeder>();
builder.Services.AddScoped<IdentidadeSeeder>();

// Regra de permissao por departamento em um unico lugar: "esta pessoa administra
// este departamento?" e pelo vinculo (VinculoDepartamento.EhAdministrador).
builder.Services.AddScoped<IBNB.Servicos.ServicoDeDepartamentos>();

// Criacao/promocao do administrador por comando de console (--criar-admin).
builder.Services.AddScoped<AdminInicialService>();

// Somente o serviço de feriados usa rede (BrasilAPI, opt-in).
builder.Services.AddHttpClient<IBNB.Services.FeriadoService>();

// A politica e anexada ao ENDPOINT da pagina, e o middleware de taxa nao separa
// metodo: sem isto abrir o formulario (GET) consumiria a mesma cota do envio
// (POST), e quem erra a senha duas vezes ficaria sem a tela para tentar de novo.
// O GET devolve licenca livre; so o POST consome cota.
static RateLimitPartition<string> SomentePost(
    HttpContext contexto,
    Func<string, RateLimitPartition<string>> particionar)
{
    var ip = contexto.Connection.RemoteIpAddress;
    var chave = ip is null
        ? "desconhecido"
        : (ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4().ToString() : ip.ToString());

    if (!HttpMethods.IsPost(contexto.Request.Method))
    {
        return RateLimitPartition.GetNoLimiter("sem-contagem-" + chave);
    }

    return particionar(chave);
}

// Limite de tentativas nas portas de identidade.
//
// Medido pela auditoria: 50 cadastros em 6,6 s, 100 tentativas de senha sem
// freio e bloqueio de conta como arma contra qualquer usuario. A navegacao
// publica NAO entra no limite - o site e consultado por muita gente no mesmo
// IP (rede da igreja) e nao pode punir quem so esta lendo o calendario.
//
// Cada politica tem o seu limitador, para que estourar o cadastro nao consuma
// a cota do login.
builder.Services.AddRateLimiter(opcoes =>
{
    opcoes.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Recusa com texto em portugues e Retry-After. Sem corpo, o usuario acha que
    // o site quebrou; e o cabecalho diz ao navegador quanto esperar.
    opcoes.OnRejected = async (contexto, tokenDeCancelamento) =>
    {
        var resposta = contexto.HttpContext.Response;
        var mensagem = "Muitas tentativas em pouco tempo. Aguarde alguns instantes e tente novamente.";

        if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
        {
            resposta.Headers.RetryAfter =
                ((int)Math.Ceiling(espera.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

            var minutos = (int)Math.Ceiling(espera.TotalMinutes);
            if (minutos > 1)
            {
                mensagem = $"Muitas tentativas em pouco tempo. Aguarde cerca de {minutos} minutos e tente novamente.";
            }
        }

        resposta.ContentType = "text/plain; charset=utf-8";
        resposta.StatusCode = StatusCodes.Status429TooManyRequests;
        await resposta.WriteAsync(mensagem, tokenDeCancelamento);
    };

    // Login: limite por IP generoso o bastante para a congregação atras do
    // mesmo roteador (uma pessoa pode errar a senha algumas vezes) e apertado o
    // bastante para inviabilizar forca bruta. 30 tentativas por minuto por IP.
    opcoes.AddPolicy(PoliticasDeLimite.Login, contexto =>
        SomentePost(contexto, chave => RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: chave,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            })));

    // Cadastro: cadastro em massa e o abuso medido. 10 contas por hora por IP.
    opcoes.AddPolicy(PoliticasDeLimite.Cadastro, contexto =>
        SomentePost(contexto, chave => RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: chave,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0
            })));

    // Recuperacao de senha: porta que dispara e-mail quando o SMTP existir.
    // 5 pedidos por hora por IP.
    opcoes.AddPolicy(PoliticasDeLimite.RecuperacaoDeSenha, contexto =>
        SomentePost(contexto, chave => RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: chave,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0
            })));

    // Login por CONTA, alem do limite por IP. Motivo do uso real: no culto a
    // igreja inteira entra pelo MESMO IP, entao o limite por IP sozinho puniria
    // a congregacao; e o atacante que troca de IP escapa do limite por IP. A
    // particao e escolhida pela propria pagina (Login.cshtml.cs), que tem o
    // e-mail aparado em maos - chave com o texto cru reabriria a evasao por
    // espaco dentro do proprio freio. Esta entrada apenas declara a politica; o
    // limiter efetivo e o singleton logo abaixo.
    opcoes.AddPolicy(PoliticasDeLimite.LoginPorConta, _ =>
        RateLimitPartition.GetNoLimiter("fora-do-uso"));
});

// Uma unica instancia de PartitionedRateLimiter<string> para a vida do processo:
// ela guarda a janela de cada particao (cada e-mail) e um limiter novo por
// requisicao zeraria a contagem a cada POST.
builder.Services.AddSingleton(_ => PartitionedRateLimiter.Create<string, string>(chave =>
    RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: chave,
        factory: _ => new FixedWindowRateLimiterOptions
        {
            // 10 falhas por hora por conta: o usuario legitimo tem margem (errou
            // a senha, tentou de novo, trocou de aparelho) e o atacante fica preso
            // numa particao so, venha de quantos IPs vier.
            PermitLimit = 10,
            Window = TimeSpan.FromHours(1),
            QueueLimit = 0
        })));

var app = builder.Build();

// Modo comando: cria/promove o AdmTI de proposito e encerra, sem subir o
// servidor web e sem rodar os seeds de startup. Ver Comandos/ComandoCriarAdmin.cs.
if (ComandoCriarAdmin.FoiSolicitado(args))
{
    var codigoSaida = await ComandoCriarAdmin.ExecutarAsync(args, app.Services);
    Environment.ExitCode = codigoSaida;
    return;
}

// Aviso de configuracao de Data Protection no log de startup. Nao derruba a
// aplicacao: sem a pasta configurada a chave cai no cofre do perfil, que funciona
// - o aviso existe para o deploy nao passar despercebido em producao.
if (string.IsNullOrWhiteSpace(pastaDeChaves))
{
    app.Logger.LogWarning(
        "DataProtection:ChavesEm nao configurado. O anel de chaves sera gravado no cofre " +
        "padrao do perfil do processo; em producao configure uma pasta propria e incluida " +
        "no backup (sem a chave, antiforgery, login e reset quebram apos restauracao).");
}
else
{
    app.Logger.LogInformation("DataProtection: chaves em {Pasta}, aplicacao {Nome}.",
        Path.GetFullPath(pastaDeChaves),
        app.Services.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>().GetType().Name);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseStaticFiles();

app.UseRouting();

// Depois do roteamento (a politica precisa do endpoint resolvido) e antes da
// autenticacao: a rajada e barrada antes de chegar ao Identity e ao hash de senha.
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

// As politicas sao anexadas ao endpoint de cada pagina. Nao basta o atributo
// [EnableRateLimiting] no modelo da pagina: no .NET 10 ele nao chega a metadata
// do endpoint do Razor Pages, e o middleware nao ve politica nenhuma (medido:
// 25 cadastros passaram sem um unico 429 com o atributo no metodo).
app.MapRazorPages().Add(endpoint => ConvencaoDeLimite.Aplicar(endpoint));

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

using (var scope = app.Services.CreateScope())
{
    try
    {
        await scope.ServiceProvider.GetRequiredService<DepartamentoSeeder>().SeedAsync();
        await scope.ServiceProvider.GetRequiredService<IdentidadeSeeder>().SeedAsync();
        await scope.ServiceProvider.GetRequiredService<VersiculosSeeder>().SeedAsync();
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Falha ao carregar os seeds iniciais.");
    }
}

app.Run();
