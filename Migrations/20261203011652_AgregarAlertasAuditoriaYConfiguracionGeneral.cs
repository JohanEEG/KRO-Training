using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KROTraining.Migrations
{
    /// <inheritdoc />
    public partial class AgregarAlertasAuditoriaYConfiguracionGeneral : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "descripcion",
                table: "AUDITORIA",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "modulo",
                table: "AUDITORIA",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "resultado",
                table: "AUDITORIA",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "ALERTA_DESERCION",
                columns: table => new
                {
                    alerta_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    cliente_id = table.Column<int>(type: "int", nullable: false),
                    prediccion_id = table.Column<int>(type: "int", nullable: false),
                    nivel_riesgo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    fecha_generacion = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysdatetime())"),
                    estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ALERTA_DESERCION", x => x.alerta_id);
                    table.ForeignKey(
                        name: "FK_ALERTA_DESERCION_CLIENTE",
                        column: x => x.cliente_id,
                        principalTable: "CLIENTE",
                        principalColumn: "usuario_id");
                    table.ForeignKey(
                        name: "FK_ALERTA_DESERCION_PREDICCION",
                        column: x => x.prediccion_id,
                        principalTable: "PREDICCION_DESERCION",
                        principalColumn: "prediccion_id");
                });

            migrationBuilder.CreateTable(
                name: "CONFIGURACION_GENERAL",
                columns: table => new
                {
                    configuracion_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nombre_gimnasio = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    telefono_contacto = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    correo_institucional = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    direccion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    dias_inactividad_riesgo = table.Column<int>(type: "int", nullable: false),
                    umbral_riesgo_alto = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    alertas_desercion_activas = table.Column<bool>(type: "bit", nullable: false),
                    mensaje_bienvenida = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    fecha_actualizacion = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysdatetime())"),
                    administrador_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CONFIGURACION_GENERAL", x => x.configuracion_id);
                    table.ForeignKey(
                        name: "FK_CONFIGURACION_GENERAL_ADMINISTRADOR",
                        column: x => x.administrador_id,
                        principalTable: "ADMINISTRADOR",
                        principalColumn: "usuario_id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ALERTA_DESERCION_CLIENTE_RIESGO_ESTADO",
                table: "ALERTA_DESERCION",
                columns: new[] { "cliente_id", "nivel_riesgo", "estado" });

            migrationBuilder.CreateIndex(
                name: "IX_ALERTA_DESERCION_FECHA",
                table: "ALERTA_DESERCION",
                column: "fecha_generacion");

            migrationBuilder.CreateIndex(
                name: "IX_ALERTA_DESERCION_prediccion_id",
                table: "ALERTA_DESERCION",
                column: "prediccion_id");

            migrationBuilder.CreateIndex(
                name: "IX_CONFIGURACION_GENERAL_administrador_id",
                table: "CONFIGURACION_GENERAL",
                column: "administrador_id");

            migrationBuilder.CreateIndex(
                name: "UQ_CONFIGURACION_GENERAL_UNICA",
                table: "CONFIGURACION_GENERAL",
                column: "configuracion_id",
                unique: true);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ALERTA_DESERCION");

            migrationBuilder.DropTable(
                name: "CONFIGURACION_GENERAL");

            migrationBuilder.DropColumn(
                name: "descripcion",
                table: "AUDITORIA");

            migrationBuilder.DropColumn(
                name: "modulo",
                table: "AUDITORIA");

            migrationBuilder.DropColumn(
                name: "resultado",
                table: "AUDITORIA");
        }
    }
}
