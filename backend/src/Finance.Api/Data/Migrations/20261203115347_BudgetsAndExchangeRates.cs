using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class BudgetsAndExchangeRates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "budgets",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    category_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    closed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_budgets", x => x.id);
                    table.CheckConstraint("ck_budgets_amount_positive", "amount > 0");
                    table.ForeignKey(
                        name: "fk_budgets_categories_category_id_user_id",
                        columns: x => new { x.category_id, x.user_id },
                        principalTable: "categories",
                        principalColumns: new[] { "id", "user_id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_budgets_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "exchange_rates",
                columns: table => new
                {
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    from_currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    to_currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    rate = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: false),
                    source = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_exchange_rates", x => new { x.from_currency, x.to_currency, x.date });
                    table.CheckConstraint("ck_exchange_rates_pair", "from_currency <> to_currency");
                    table.CheckConstraint("ck_exchange_rates_rate_positive", "rate > 0");
                });

            migrationBuilder.CreateIndex(
                name: "ix_budgets_category_id_user_id",
                table: "budgets",
                columns: new[] { "category_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_budgets_user_id_category_id",
                table: "budgets",
                columns: new[] { "user_id", "category_id" },
                unique: true,
                filter: "closed_at IS NULL");

            // Same rules as Domain.CurrencyConverter: price of 1 unit in UAH on a date, taking the latest rate on or
            // before it, or the earliest later one when the date precedes all known rates.
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION uah_rate(p_currency text, p_date date) RETURNS numeric
                LANGUAGE sql STABLE AS $$
                    SELECT CASE WHEN p_currency = 'UAH' THEN 1::numeric ELSE COALESCE(
                        (SELECT rate FROM exchange_rates
                          WHERE from_currency = p_currency AND to_currency = 'UAH' AND date <= p_date
                          ORDER BY date DESC LIMIT 1),
                        (SELECT rate FROM exchange_rates
                          WHERE from_currency = p_currency AND to_currency = 'UAH'
                          ORDER BY date LIMIT 1)) END
                $$;

                CREATE OR REPLACE FUNCTION convert_amount(p_amount numeric, p_from text, p_to text, p_date date) RETURNS numeric
                LANGUAGE sql STABLE AS $$
                    SELECT CASE WHEN p_from = p_to THEN p_amount
                                ELSE round(p_amount * uah_rate(p_from, p_date) / uah_rate(p_to, p_date), 2) END
                $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS convert_amount(numeric, text, text, date); DROP FUNCTION IF EXISTS uah_rate(text, date);");
            migrationBuilder.DropTable(
                name: "budgets");

            migrationBuilder.DropTable(
                name: "exchange_rates");
        }
    }
}
