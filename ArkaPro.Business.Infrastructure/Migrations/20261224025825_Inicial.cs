using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArkaPro.Business.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "COLABORADOR",
                columns: table => new
                {
                    CD_COLABORADOR = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_USUARIO = table.Column<Guid>(type: "uuid", nullable: false),
                    STATUS = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ATIVO = table.Column<bool>(type: "boolean", nullable: false),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CD_USUARIO_CRIACAO = table.Column<Guid>(type: "uuid", nullable: true),
                    DT_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CD_USUARIO_ATUALIZACAO = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_COLABORADOR", x => x.CD_COLABORADOR);
                });

            migrationBuilder.CreateTable(
                name: "CONTATO",
                columns: table => new
                {
                    CD_CONTATO = table.Column<Guid>(type: "uuid", nullable: false),
                    TIPO = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DSC_CONTATO = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    PRINCIPAL = table.Column<bool>(type: "boolean", nullable: false),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DT_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CONTATO", x => x.CD_CONTATO);
                });

            migrationBuilder.CreateTable(
                name: "DOCUMENTO",
                columns: table => new
                {
                    CD_DOCUMENTO = table.Column<Guid>(type: "uuid", nullable: false),
                    TIPO = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NUMERO = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PRINCIPAL = table.Column<bool>(type: "boolean", nullable: false),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DT_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DOCUMENTO", x => x.CD_DOCUMENTO);
                });

            migrationBuilder.CreateTable(
                name: "EMPRESA",
                columns: table => new
                {
                    CD_EMPRESA = table.Column<Guid>(type: "uuid", nullable: false),
                    TIPO = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ATIVO = table.Column<bool>(type: "boolean", nullable: false),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CD_USUARIO_CRIACAO = table.Column<Guid>(type: "uuid", nullable: true),
                    DT_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CD_USUARIO_ATUALIZACAO = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EMPRESA", x => x.CD_EMPRESA);
                });

            migrationBuilder.CreateTable(
                name: "ENDERECO",
                columns: table => new
                {
                    CD_ENDERECO = table.Column<Guid>(type: "uuid", nullable: false),
                    CEP = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    LOGRADOURO = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    NUMERO = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    COMPLEMENTO = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    BAIRRO = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CIDADE = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    UF = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PAIS = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DT_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ENDERECO", x => x.CD_ENDERECO);
                });

            migrationBuilder.CreateTable(
                name: "IMPORTACAO",
                columns: table => new
                {
                    NOME = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DT_IMPORTACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CONTAGENS = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IMPORTACAO", x => x.NOME);
                });

            migrationBuilder.CreateTable(
                name: "EMPRESA_CONTATO",
                columns: table => new
                {
                    CD_EMPRESA = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_CONTATO = table.Column<Guid>(type: "uuid", nullable: false),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EMPRESA_CONTATO", x => new { x.CD_EMPRESA, x.CD_CONTATO });
                    table.ForeignKey(
                        name: "FK_EMPRESA_CONTATO_CD_CONTATO",
                        column: x => x.CD_CONTATO,
                        principalTable: "CONTATO",
                        principalColumn: "CD_CONTATO",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EMPRESA_CONTATO_CD_EMPRESA",
                        column: x => x.CD_EMPRESA,
                        principalTable: "EMPRESA",
                        principalColumn: "CD_EMPRESA",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EMPRESA_DOCUMENTO",
                columns: table => new
                {
                    CD_EMPRESA = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_DOCUMENTO = table.Column<Guid>(type: "uuid", nullable: false),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EMPRESA_DOCUMENTO", x => new { x.CD_EMPRESA, x.CD_DOCUMENTO });
                    table.ForeignKey(
                        name: "FK_EMPRESA_DOCUMENTO_CD_DOCUMENTO",
                        column: x => x.CD_DOCUMENTO,
                        principalTable: "DOCUMENTO",
                        principalColumn: "CD_DOCUMENTO",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EMPRESA_DOCUMENTO_CD_EMPRESA",
                        column: x => x.CD_EMPRESA,
                        principalTable: "EMPRESA",
                        principalColumn: "CD_EMPRESA",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EMPRESA_PERFIL",
                columns: table => new
                {
                    CD_EMPRESA_PERFIL = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_EMPRESA = table.Column<Guid>(type: "uuid", nullable: false),
                    NOME = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    REGIME_TRIBUTARIO = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    URL_LOGO = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DT_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EMPRESA_PERFIL", x => x.CD_EMPRESA_PERFIL);
                    table.ForeignKey(
                        name: "FK_EMPRESA_PERFIL_CD_EMPRESA",
                        column: x => x.CD_EMPRESA,
                        principalTable: "EMPRESA",
                        principalColumn: "CD_EMPRESA",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ONBOARDING_EMPRESA",
                columns: table => new
                {
                    CD_EMPRESA = table.Column<Guid>(type: "uuid", nullable: false),
                    ATIVO = table.Column<bool>(type: "boolean", nullable: false),
                    DT_BOAS_VINDAS = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ONBOARDING_EMPRESA", x => x.CD_EMPRESA);
                    table.ForeignKey(
                        name: "FK_ONBOARDING_EMPRESA_CD_EMPRESA",
                        column: x => x.CD_EMPRESA,
                        principalTable: "EMPRESA",
                        principalColumn: "CD_EMPRESA",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EMPRESA_ENDERECO",
                columns: table => new
                {
                    CD_EMPRESA = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_ENDERECO = table.Column<Guid>(type: "uuid", nullable: false),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EMPRESA_ENDERECO", x => new { x.CD_EMPRESA, x.CD_ENDERECO });
                    table.ForeignKey(
                        name: "FK_EMPRESA_ENDERECO_CD_EMPRESA",
                        column: x => x.CD_EMPRESA,
                        principalTable: "EMPRESA",
                        principalColumn: "CD_EMPRESA",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EMPRESA_ENDERECO_CD_ENDERECO",
                        column: x => x.CD_ENDERECO,
                        principalTable: "ENDERECO",
                        principalColumn: "CD_ENDERECO",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UNIDADE_OPERACIONAL",
                columns: table => new
                {
                    CD_UNIDADE_OPERACIONAL = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_EMPRESA = table.Column<Guid>(type: "uuid", nullable: false),
                    TIPO = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CD_ENDERECO = table.Column<Guid>(type: "uuid", nullable: true),
                    ATIVO = table.Column<bool>(type: "boolean", nullable: false),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CD_USUARIO_CRIACAO = table.Column<Guid>(type: "uuid", nullable: true),
                    DT_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CD_USUARIO_ATUALIZACAO = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UNIDADE_OPERACIONAL", x => x.CD_UNIDADE_OPERACIONAL);
                    table.ForeignKey(
                        name: "FK_UNIDADE_OPERACIONAL_CD_EMPRESA",
                        column: x => x.CD_EMPRESA,
                        principalTable: "EMPRESA",
                        principalColumn: "CD_EMPRESA",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UNIDADE_OPERACIONAL_CD_ENDERECO",
                        column: x => x.CD_ENDERECO,
                        principalTable: "ENDERECO",
                        principalColumn: "CD_ENDERECO",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "COLABORADOR_UNIDADE_OPERACIONAL",
                columns: table => new
                {
                    CD_COLABORADOR = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_UNIDADE_OPERACIONAL = table.Column<Guid>(type: "uuid", nullable: false),
                    FUNCAO = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    DT_INICIO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DT_FIM = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PRINCIPAL = table.Column<bool>(type: "boolean", nullable: true),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CD_USUARIO_CRIACAO = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_COLABORADOR_UNIDADE_OPERACIONAL", x => new { x.CD_COLABORADOR, x.CD_UNIDADE_OPERACIONAL });
                    table.ForeignKey(
                        name: "FK_COLABORADOR_UNIDADE_OPERACIONAL_CD_COLABORADOR",
                        column: x => x.CD_COLABORADOR,
                        principalTable: "COLABORADOR",
                        principalColumn: "CD_COLABORADOR",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_COLABORADOR_UNIDADE_OPERACIONAL_CD_UNIDADE_OPERACIONAL",
                        column: x => x.CD_UNIDADE_OPERACIONAL,
                        principalTable: "UNIDADE_OPERACIONAL",
                        principalColumn: "CD_UNIDADE_OPERACIONAL",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_COLABORADOR_CD_USUARIO",
                table: "COLABORADOR",
                column: "CD_USUARIO",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_COLABORADOR_UNIDADE_OPERACIONAL_CD_UNIDADE_OPERACIONAL",
                table: "COLABORADOR_UNIDADE_OPERACIONAL",
                column: "CD_UNIDADE_OPERACIONAL");

            migrationBuilder.CreateIndex(
                name: "UK_COLABORADOR_UNIDADE_OPERACIONAL",
                table: "COLABORADOR_UNIDADE_OPERACIONAL",
                columns: new[] { "CD_COLABORADOR", "CD_UNIDADE_OPERACIONAL" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EMPRESA_CONTATO_CD_CONTATO",
                table: "EMPRESA_CONTATO",
                column: "CD_CONTATO");

            migrationBuilder.CreateIndex(
                name: "IX_EMPRESA_DOCUMENTO_CD_DOCUMENTO",
                table: "EMPRESA_DOCUMENTO",
                column: "CD_DOCUMENTO");

            migrationBuilder.CreateIndex(
                name: "IX_EMPRESA_ENDERECO_CD_ENDERECO",
                table: "EMPRESA_ENDERECO",
                column: "CD_ENDERECO");

            migrationBuilder.CreateIndex(
                name: "IX_EMPRESA_PERFIL_CD_EMPRESA",
                table: "EMPRESA_PERFIL",
                column: "CD_EMPRESA",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UNIDADE_OPERACIONAL_CD_EMPRESA",
                table: "UNIDADE_OPERACIONAL",
                column: "CD_EMPRESA");

            migrationBuilder.CreateIndex(
                name: "IX_UNIDADE_OPERACIONAL_CD_ENDERECO",
                table: "UNIDADE_OPERACIONAL",
                column: "CD_ENDERECO");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "COLABORADOR_UNIDADE_OPERACIONAL");

            migrationBuilder.DropTable(
                name: "EMPRESA_CONTATO");

            migrationBuilder.DropTable(
                name: "EMPRESA_DOCUMENTO");

            migrationBuilder.DropTable(
                name: "EMPRESA_ENDERECO");

            migrationBuilder.DropTable(
                name: "EMPRESA_PERFIL");

            migrationBuilder.DropTable(
                name: "IMPORTACAO");

            migrationBuilder.DropTable(
                name: "ONBOARDING_EMPRESA");

            migrationBuilder.DropTable(
                name: "COLABORADOR");

            migrationBuilder.DropTable(
                name: "UNIDADE_OPERACIONAL");

            migrationBuilder.DropTable(
                name: "CONTATO");

            migrationBuilder.DropTable(
                name: "DOCUMENTO");

            migrationBuilder.DropTable(
                name: "EMPRESA");

            migrationBuilder.DropTable(
                name: "ENDERECO");
        }
    }
}
