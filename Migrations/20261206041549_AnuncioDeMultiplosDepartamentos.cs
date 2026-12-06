using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IBNB.Migrations
{
    /// <summary>
    /// Troca o departamento unico de AspNetUsers por VinculosDepartamento
    /// (muitos para muitos com a marca de administracao).
    ///
    /// ATENCAO: a ordem do corpo foi escrita a mao. O scaffold do EF Core coloca o
    /// DROP COLUMN "DepartamentoId" ANTES de criar a tabela nova, o que apagaria o
    /// departamento de quem ja estava vinculado (as 3 contas da base). A ordem
    /// correta e: criar a tabela, COPIAR, conferir que a copia aconteceu, e so
    /// entao remover a coluna antiga. Leia a secao 3 antes de mexer.
    /// </summary>
    public partial class AnuncioDeMultiplosDepartamentos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Tabela nova. Nao toca em AspNetUsers.DepartamentoId ainda.
            migrationBuilder.CreateTable(
                name: "VinculosDepartamento",
                columns: table => new
                {
                    UsuarioId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    DepartamentoId = table.Column<int>(type: "integer", nullable: false),
                    EhAdministrador = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VinculosDepartamento", x => new { x.UsuarioId, x.DepartamentoId });
                    table.ForeignKey(
                        name: "FK_VinculosDepartamento_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VinculosDepartamento_Departamentos_DepartamentoId",
                        column: x => x.DepartamentoId,
                        principalTable: "Departamentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VinculosDepartamento_Administradores",
                table: "VinculosDepartamento",
                column: "DepartamentoId",
                filter: "\"EhAdministrador\"");

            // 2. COPIA o departamento unico de cada conta para um vinculo.
            //
            // EhAdministrador = false de proposito: ate agora DepartamentoId nunca
            // dava poder de administracao (a autorizacao olhava o papel), entao
            // copiar como membro preserva o comportamento de ontem. Quem deve
            // administrar ganha a marca pelo /Admin, de forma explicita.
            //
            // O WHERE DepartamentoId IS NOT NULL e obrigatorio: sem ele o INSERT
            // tentaria gravar NULL na chave da tabela nova e a migration falharia;
            // e as contas sem departamento (2 das 3 atuais) nao devem gerar linha.
            //
            // ON CONFLICT DO NOTHING protege contra a conta que ja aparecesse na
            // tabela nova por algum caminho (base que rodou um esboco desta
            // migration): repetir a copia nao estoura a chave composta.
            migrationBuilder.Sql(
                """
                INSERT INTO "VinculosDepartamento" ("UsuarioId", "DepartamentoId", "EhAdministrador")
                SELECT u."Id", u."DepartamentoId", FALSE
                FROM "AspNetUsers" u
                WHERE u."DepartamentoId" IS NOT NULL
                ON CONFLICT ("UsuarioId", "DepartamentoId") DO NOTHING;
                """);

            // 3. Trava de preservacao. Se a copia tinha o que copiar e nada chegou
            // na tabela nova, aborta AQUI, ANTES do DROP: a coluna
            // DepartamentoId ainda existe e o texto de erro orienta a restaurar.
            // Erro em SQL e capturado pelo EF Core e a transacao da migration e
            // desfeita, entao a base nao fica no meio do caminho.
            migrationBuilder.Sql(
                """
                DO $$
                DECLARE
                    esperado integer;
                    copiado integer;
                BEGIN
                    SELECT count(*) INTO esperado
                    FROM "AspNetUsers"
                    WHERE "DepartamentoId" IS NOT NULL;

                    SELECT count(*) INTO copiado
                    FROM "VinculosDepartamento";

                    IF esperado > 0 AND copiado = 0 THEN
                        RAISE EXCEPTION
                            'Copia de departamentos falhou: % conta(s) tinham departamento e nenhum vinculo foi criado. Coluna AspNetUsers.DepartamentoId preservada; restaure o backup e revise a migration.',
                            esperado;
                    END IF;

                    RAISE NOTICE 'VinculosDepartamento: % vinculo(s) copiado(s) de % conta(s) com departamento.', copiado, esperado;
                END $$;
                """);

            // 4. So agora remove a coluna antiga e a FK/indice que existiam para ela.
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_Departamentos_DepartamentoId",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_DepartamentoId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "DepartamentoId",
                table: "AspNetUsers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Volta a coluna unica. Pessoa em varios departamentos nao cabe numa
            // coluna so: por isso a volta usa o MENOR DepartamentoId de cada pessoa
            // (o primeiro cadastrado), e nao um id qualquer. O vinculo de
            // administracao tambem nao tem para onde ir - a coluna antiga nao
            // guardava essa informacao.
            migrationBuilder.AddColumn<int>(
                name: "DepartamentoId",
                table: "AspNetUsers",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE "AspNetUsers" u
                SET "DepartamentoId" = v."DepartamentoId"
                FROM (
                    SELECT "UsuarioId", MIN("DepartamentoId") AS "DepartamentoId"
                    FROM "VinculosDepartamento"
                    GROUP BY "UsuarioId"
                ) v
                WHERE v."UsuarioId" = u."Id";
                """);

            migrationBuilder.DropTable(
                name: "VinculosDepartamento");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_DepartamentoId",
                table: "AspNetUsers",
                column: "DepartamentoId");

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_Departamentos_DepartamentoId",
                table: "AspNetUsers",
                column: "DepartamentoId",
                principalTable: "Departamentos",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
