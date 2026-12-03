using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RecurringTemplates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "occurrence_date",
                table: "transactions",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "recurring_template_id",
                table: "transactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "recurring_templates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    category_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    frequency = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    next_run_date = table.Column<DateOnly>(type: "date", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_recurring_templates", x => x.id);
                    table.CheckConstraint("ck_recurring_templates_amount_positive", "amount > 0");
                    table.CheckConstraint("ck_recurring_templates_frequency", "frequency IN ('Weekly', 'Monthly')");
                    table.CheckConstraint("ck_recurring_templates_type", "type IN ('Income', 'Expense')");
                    table.ForeignKey(
                        name: "fk_recurring_templates_accounts_account_id_user_id",
                        columns: x => new { x.account_id, x.user_id },
                        principalTable: "accounts",
                        principalColumns: new[] { "id", "user_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_recurring_templates_categories_category_id_user_id",
                        columns: x => new { x.category_id, x.user_id },
                        principalTable: "categories",
                        principalColumns: new[] { "id", "user_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_recurring_templates_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_transactions_recurring_template_id_occurrence_date",
                table: "transactions",
                columns: new[] { "recurring_template_id", "occurrence_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_recurring_templates_account_id_user_id",
                table: "recurring_templates",
                columns: new[] { "account_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_recurring_templates_category_id_user_id",
                table: "recurring_templates",
                columns: new[] { "category_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_recurring_templates_next_run_date",
                table: "recurring_templates",
                column: "next_run_date",
                filter: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_recurring_templates_user_id",
                table: "recurring_templates",
                column: "user_id");

            migrationBuilder.AddForeignKey(
                name: "fk_transactions_recurring_templates_recurring_template_id",
                table: "transactions",
                column: "recurring_template_id",
                principalTable: "recurring_templates",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_transactions_recurring_templates_recurring_template_id",
                table: "transactions");

            migrationBuilder.DropTable(
                name: "recurring_templates");

            migrationBuilder.DropIndex(
                name: "ix_transactions_recurring_template_id_occurrence_date",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "occurrence_date",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "recurring_template_id",
                table: "transactions");
        }
    }
}
