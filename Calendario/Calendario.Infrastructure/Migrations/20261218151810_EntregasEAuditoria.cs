using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Calendario.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EntregasEAuditoria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "EntregaId",
                table: "Pendencias",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Entregas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PendenciaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ResponsavelId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ResponsavelNome = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    EntregueEm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EscritorioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ComprovanteCaminho = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ComprovanteHashSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ComprovanteNomeArquivo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ComprovanteTamanhoBytes = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entregas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EventosAuditoria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PendenciaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ResponsavelId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ResponsavelNome = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    OcorridoEm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Detalhes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    EscritorioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventosAuditoria", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Entregas_PendenciaId",
                table: "Entregas",
                column: "PendenciaId");

            migrationBuilder.CreateIndex(
                name: "IX_EventosAuditoria_PendenciaId",
                table: "EventosAuditoria",
                column: "PendenciaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Entregas");

            migrationBuilder.DropTable(
                name: "EventosAuditoria");

            migrationBuilder.DropColumn(
                name: "EntregaId",
                table: "Pendencias");
        }
    }
}
