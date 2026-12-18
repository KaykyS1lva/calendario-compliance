using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Calendario.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PendenciasEFeriados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Feriados",
                columns: table => new
                {
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Descricao = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Feriados", x => x.Data);
                });

            migrationBuilder.CreateTable(
                name: "Pendencias",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TipoCodigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Prazo = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EscritorioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompetenciaAno = table.Column<int>(type: "int", nullable: false),
                    CompetenciaMes = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pendencias", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Pendencias_EscritorioId_ClienteId_TipoCodigo",
                table: "Pendencias",
                columns: new[] { "EscritorioId", "ClienteId", "TipoCodigo" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Feriados");

            migrationBuilder.DropTable(
                name: "Pendencias");
        }
    }
}
