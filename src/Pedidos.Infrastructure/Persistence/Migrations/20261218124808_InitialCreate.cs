using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Pedidos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Pedidos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NumeroPedido = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    Cliente = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime", nullable: false),
                    Total = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    Eliminado = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminadoPor = table.Column<string>(type: "varchar(150)", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreadoPor = table.Column<string>(type: "varchar(150)", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<string>(type: "varchar(150)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pedidos", x => x.Id);
                    table.CheckConstraint("CK_Pedidos_Estado", "[Estado] IN ('Registrado', 'EnProceso', 'Enviado', 'Entregado', 'Cancelado')");
                    table.CheckConstraint("CK_Pedidos_Total_Positivo", "[Total] > 0");
                });

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Email = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false),
                    NombreCompleto = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false),
                    PasswordHash = table.Column<string>(type: "varchar(255)", nullable: false),
                    Rol = table.Column<string>(type: "varchar(20)", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Pedidos",
                columns: new[] { "Id", "Cliente", "CreadoPor", "EliminadoPor", "Estado", "Fecha", "FechaCreacion", "FechaEliminacion", "FechaModificacion", "ModificadoPor", "NumeroPedido", "Total" },
                values: new object[,]
                {
                    { 1, "Juan Perez", "seed", null, "Registrado", new DateTime(2025, 1, 10, 0, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, "PED-001", 250.75m },
                    { 2, "María Gómez", "seed", null, "EnProceso", new DateTime(2025, 1, 12, 0, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, "PED-002", 1320.00m },
                    { 3, "Comercial Andina S.A.C.", "seed", null, "Enviado", new DateTime(2025, 1, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, "PED-003", 5480.90m },
                    { 4, "Carlos Ramírez", "seed", null, "Entregado", new DateTime(2025, 1, 18, 0, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, "PED-004", 89.99m },
                    { 5, "Lucía Fernández", "seed", null, "Cancelado", new DateTime(2025, 1, 20, 0, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, "PED-005", 640.50m },
                    { 6, "Distribuidora del Sur", "seed", null, "Registrado", new DateTime(2025, 2, 2, 0, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, "PED-006", 12750.00m },
                    { 7, "Ana Torres", "seed", null, "EnProceso", new DateTime(2025, 2, 5, 0, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, "PED-007", 310.25m },
                    { 8, "Pedro Castillo", "seed", null, "Entregado", new DateTime(2025, 2, 9, 0, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, "PED-008", 1999.99m }
                });

            migrationBuilder.InsertData(
                table: "Usuarios",
                columns: new[] { "Id", "Activo", "Email", "FechaCreacion", "NombreCompleto", "PasswordHash", "Rol" },
                values: new object[,]
                {
                    { 1, true, "admin@pedidos.com", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Administrador del Sistema", "$2a$11$so8C5AtLTxSPYO0A42N2muoxJQsB07eoe5DbVHt3Egoqs3clcDCpu", "Admin" },
                    { 2, true, "user@email.com", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Usuario Operador", "$2a$11$WTe0Y5uJdYee4k1s04H0B.NbIdysrkac5pP9jyeVUtUkBmt3pUUzW", "User" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Pedidos_Eliminado_Fecha",
                table: "Pedidos",
                columns: new[] { "Eliminado", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Pedidos_Estado",
                table: "Pedidos",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "UX_Pedidos_NumeroPedido",
                table: "Pedidos",
                column: "NumeroPedido",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Usuarios_Email",
                table: "Usuarios",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Pedidos");

            migrationBuilder.DropTable(
                name: "Usuarios");
        }
    }
}
