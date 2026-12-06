using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using IBNB.Models;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace IBNB.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Evento> Eventos { get; set; } = null!;
        public DbSet<Aniversariante> Aniversariantes { get; set; } = null!;
        public DbSet<Departamento> Departamentos { get; set; } = null!;
        public DbSet<Versiculo> Versiculos { get; set; } = null!;
        public DbSet<VersiculoDoDia> VersiculosDoDia { get; set; } = null!;
        public DbSet<VinculoDepartamento> VinculosDepartamento { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Filtro Global: toda query feita pelo EF Core vai ignorar registros inativos
            builder.Entity<Evento>().HasQueryFilter(e => e.IsAtivo);
            builder.Entity<Evento>().Property(e => e.Departamento).HasMaxLength(60);
            builder.Entity<Aniversariante>().HasQueryFilter(a => a.IsAtivo);

            builder.Entity<Departamento>(entity =>
            {
                entity.Property(d => d.Nome).HasMaxLength(80).IsRequired();
                entity.Property(d => d.Slug).HasMaxLength(80).IsRequired();
                entity.Property(d => d.Cor).HasMaxLength(20).IsRequired();

                // Exclusivo e propriedade e nao regra no codigo: Homens e Mulheres
                // ficam marcados no banco. O default(false) e o mesmo da migration -
                // com ele a coluna nova entra sem reescrever a tabela, e o seeder
                // (idempotente por Slug) corrige bancos que nasceram com a flag zero.
                entity.Property(d => d.Exclusivo).IsRequired().HasDefaultValue(false);

                entity.HasIndex(d => d.Slug).IsUnique();
            });

            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(u => u.NomeCompleto).HasMaxLength(120);

                // Coluna "date" no PostgreSQL: guarda dia/mes/ano sem hora e sem fuso.
                // DateOnly e mapeado nativamente pelo Npgsql 10.
                entity.Property(u => u.DataNascimento).HasColumnType("date");
            });

            // Vinculo pessoa <-> departamento: muitos para muitos com dado proprio
            // (EhAdministrador). Chave composta impede a mesma pessoa de aparecer
            // duas vezes no mesmo departamento, e o indice por DepartamentoId cobre
            // a pergunta "quem administra este departamento?", que e a consulta da
            // autorizacao de eventos.
            builder.Entity<VinculoDepartamento>(entity =>
            {
                entity.HasKey(v => new { v.UsuarioId, v.DepartamentoId });

                // A FK segue o comprimento da coluna Id de AspNetUsers (Identity usa
                // varchar(450)). Sem o HasMaxLength, o Npgsql criaria varchar(32) e o
                // relacionamento nao poderia ser criado.
                entity.Property(v => v.UsuarioId).HasMaxLength(450);

                entity.HasOne(v => v.Usuario)
                    .WithMany(u => u.Departamentos)
                    .HasForeignKey(v => v.UsuarioId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Restrict e nao Cascade: apagar um departamento nao pode levar junto
                // o registro de participacao das pessoas. Como Departamento nao tem
                // soft delete hoje, a recusa segue a regra de nao perder historico
                // de quem pertence a que.
                entity.HasOne(v => v.Departamento)
                    .WithMany(d => d.Vinculos)
                    .HasForeignKey(v => v.DepartamentoId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(v => v.DepartamentoId)
                    .HasDatabaseName("IX_VinculosDepartamento_DepartamentoId");

                // Filtro parcial para a consulta de autorizacao: so os vinculos de
                // administracao interessam no caminho "pode gerenciar eventos deste
                // departamento?".
                entity.HasIndex(v => v.DepartamentoId)
                    .HasDatabaseName("IX_VinculosDepartamento_Administradores")
                    .HasFilter("\"EhAdministrador\"");
            });

            builder.Entity<Versiculo>(entity =>
            {
                entity.Property(v => v.Referencia).HasMaxLength(120).IsRequired();
                entity.Property(v => v.Texto).IsRequired();
                entity.Property(v => v.Traducao).HasMaxLength(40).IsRequired();
                entity.Property(v => v.Autor).HasMaxLength(80);
                entity.HasIndex(v => new { v.Referencia, v.Traducao }).IsUnique();
            });

            builder.Entity<VersiculoDoDia>(entity =>
            {
                entity.HasKey(v => v.Data);
                entity.HasOne(v => v.Versiculo)
                    .WithMany()
                    .HasForeignKey(v => v.VersiculoId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }

        // Transforma Exclusões em Inativações (soft delete).
        // Centralizado aqui para valer nos caminhos síncrono e assíncrono.
        private void AplicarSoftDelete()
        {
            foreach (var entry in ChangeTracker.Entries<ISoftDeletable>())
            {
                if (entry.State == EntityState.Deleted)
                {
                    // Muda o estado de "Deletado" para "Modificado"
                    entry.State = EntityState.Modified;
                    entry.Entity.IsAtivo = false;
                    entry.Entity.DeletedAt = DateTime.UtcNow;
                    // entry.Entity.DeletedPor = _currentUser; // Pode ser adicionado futuramente
                }
            }
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            AplicarSoftDelete();

            return base.SaveChangesAsync(cancellationToken);
        }

        // O caminho sincrono repete a regra, senao o soft delete poderia ser
        // furado por codigo que use SaveChanges() direto (exclusao real).
        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            AplicarSoftDelete();

            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override int SaveChanges()
        {
            AplicarSoftDelete();

            return base.SaveChanges();
        }
    }
}
