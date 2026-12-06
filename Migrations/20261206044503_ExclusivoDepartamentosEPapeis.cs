using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IBNB.Migrations
{
    /// <summary>
    /// Reduz o modelo de permissao de 5 papeis para 3 e cria a regra de
    /// departamento exclusivo.
    ///
    ///   1. Coluna Departamentos.Exclusivo (boolean NOT NULL DEFAULT false).
    ///   2. UPDATE marcando Homens e Mulheres como exclusivos - o DEFAULT false
    ///      faz a coluna nascer certa para os departamentos mistos e errada para
    ///      os dois exclusivos; sem o UPDATE, Homens e Mulheres ficariam como
    ///      mistos em toda base que ja existe.
    ///   3. DADOS: quem tinha o papel AdmDepartamento (ou GestorEventos) vira
    ///      Membro. O poder de departamento passa a vir da marca
    ///      VinculoDepartamento.EhAdministrador, nao do papel.
    ///   4. AspNetRoles: as duas roles antigas sao removidas, depois que ninguem
    ///      mais as possui.
    ///
    /// ATENCAO (mesma licao da migration anterior): a ordem e escrita a mao. O
    /// scaffold colocaria os DELETE antes da migracao de dados e as contas
    /// ficariam sem papel nenhum. Leia a secao 3 antes de mexer.
    /// </summary>
    public partial class ExclusivoDepartamentosEPapeis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Coluna nova. O default (false) evita reescrever a tabela e serve
            // como "misto" ate o UPDATE abaixo marcar os dois exclusivos.
            migrationBuilder.AddColumn<bool>(
                name: "Exclusivo",
                table: "Departamentos",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // 2. Homens e Mulheres sao os exclusivos. A comparacao e pelo Slug, e
            // nao pelo nome: o Slug e a chave estavel do seeder e nao depende da
            // grafia (o nome de Diaconos, por exemplo, tem acento).
            migrationBuilder.Sql(
                """
                UPDATE "Departamentos"
                SET "Exclusivo" = TRUE
                WHERE "Slug" IN ('homens', 'mulheres');
                """);

            // 2b. Trava: se o slug mudou em alguma base, o UPDATE acima nao pegou
            // nada e Homens/Mulheres ficariam mistos em silencio. O RAISE aborta a
            // migration inteira (e a transacao desfaz a coluna), que e melhor do
            // que seguir com a regra de exclusividade sem efeito.
            migrationBuilder.Sql(
                """
                DO $$
                DECLARE
                    exclusivos integer;
                    total integer;
                BEGIN
                    SELECT count(*) INTO exclusivos
                    FROM "Departamentos"
                    WHERE "Exclusivo" = TRUE;

                    SELECT count(*) INTO total
                    FROM "Departamentos";

                    -- A trava so vale quando a base JA tinha departamentos antes
                    -- desta migration. Em base vazia (instalacao nova, banco de
                    -- teste, restore limpo) nenhum departamento existe ainda: o
                    -- DepartamentoSeeder roda depois, no boot, e e ele quem marca
                    -- Homens e Mulheres como exclusivos. Sem esta condicao a
                    -- migration abortava em base nova com "esperava 2 e marcou 0".
                    IF total > 0 AND exclusivos < 2 THEN
                        RAISE EXCEPTION
                            'ExclusivoDepartamentosEPapeis: a base tem % departamento(s) mas so % marcado(s) como exclusivo. Esperava homens e mulheres. Confira os Slugs antes de rodar.',
                            total, exclusivos;
                    END IF;
                END $$;
                """);

            // 3. DADOS dos papeis.
            //
            // AdmDepartamento e GestorEventos deixam de existir. Quem os tinha
            // passa a ser Membro: e o papel certo para quem participa da igreja.
            // O poder que essas duas roles davam (eventos, membros) agora vem do
            // vinculo (VinculoDepartamento.EhAdministrador), que NAO e tocado
            // aqui de proposito - converter papel em marca de administracao sem a
            // decisao do AdmTI daria poder a quem nao deveria ter.
            //
            // ON CONFLICT DO NOTHING: quem ja era Membro nao duplica a linha em
            // AspNetUserRoles (a PK e (UserId, RoleId)).
            migrationBuilder.Sql(
                """
                INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
                SELECT ur."UserId", r_membro."Id"
                FROM "AspNetUserRoles" ur
                INNER JOIN "AspNetRoles" r_antigo ON r_antigo."Id" = ur."RoleId"
                CROSS JOIN "AspNetRoles" r_membro
                WHERE r_antigo."NormalizedName" IN ('ADMDEPARTAMENTO', 'GESTOREVENTOS')
                  AND r_membro."NormalizedName" = 'MEMBRO'
                ON CONFLICT ("UserId", "RoleId") DO NOTHING;
                """);

            // 4. Remove os vinculos com as roles antigas. Sem este DELETE, o
            // DELETE das roles abaixo falharia na FK de AspNetUserRoles.
            migrationBuilder.Sql(
                """
                DELETE FROM "AspNetUserRoles"
                WHERE "RoleId" IN (
                    SELECT "Id" FROM "AspNetRoles"
                    WHERE "NormalizedName" IN ('ADMDEPARTAMENTO', 'GESTOREVENTOS')
                );
                """);

            // 4b. Trava: ninguem pode ficar sem papel depois da conversao. Se uma
            // conta tivesse SO a role antiga e a role Membro nao existisse na base
            // (base que nunca subiu com o seeder), o passo 3 nao teria para onde
            // converter e o passo 4 deixaria a conta orfa. Melhor abortar.
            migrationBuilder.Sql(
                """
                DO $$
                DECLARE
                    orfaos integer;
                BEGIN
                    SELECT count(*) INTO orfaos
                    FROM "AspNetUsers" u
                    WHERE EXISTS (
                        SELECT 1 FROM "AspNetUserRoles" ur
                        INNER JOIN "AspNetRoles" r ON r."Id" = ur."RoleId"
                        WHERE ur."UserId" = u."Id"
                    )
                    AND NOT EXISTS (
                        SELECT 1 FROM "AspNetUserRoles" ur2
                        INNER JOIN "AspNetRoles" r2 ON r2."Id" = ur2."RoleId"
                        WHERE ur2."UserId" = u."Id"
                          AND r2."NormalizedName" IN ('ADMTI', 'MEMBRO', 'VISITANTE')
                    );

                    IF orfaos > 0 THEN
                        RAISE EXCEPTION
                            'ExclusivoDepartamentosEPapeis: % conta(s) ficariam sem papel reconhecido. Nenhuma role foi removida.',
                            orfaos;
                    END IF;
                END $$;
                """);

            // 4c. Agora as roles podem sair. Este DELETE e o unico efeito
            // destrutivo do arquivo e atinge apenas as duas linhas de AspNetRoles
            // que nao existem mais no modelo.
            migrationBuilder.Sql(
                """
                DELETE FROM "AspNetRoles"
                WHERE "NormalizedName" IN ('ADMDEPARTAMENTO', 'GESTOREVENTOS');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Volta as duas roles vazias (ninguem recebe de volta: a informacao de
            // quem era AdmDepartamento foi consumida pela conversao para Membro,
            // e recompor isso seria adivinhar). Recria a coluna como estava.
            migrationBuilder.Sql(
                """
                INSERT INTO "AspNetRoles" ("Id", "Name", "NormalizedName", "ConcurrencyStamp")
                SELECT gen_random_uuid()::text, v.nome, upper(v.nome), gen_random_uuid()::text
                FROM (VALUES ('GestorEventos'), ('AdmDepartamento')) AS v(nome)
                WHERE NOT EXISTS (
                    SELECT 1 FROM "AspNetRoles" r WHERE r."NormalizedName" = upper(v.nome)
                );
                """);

            migrationBuilder.DropColumn(
                name: "Exclusivo",
                table: "Departamentos");
        }
    }
}
