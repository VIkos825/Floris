using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Floris.Migrations
{
    /// <inheritdoc />
    public partial class AddSlotUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DeliverySlots_StoreId_SlotDate",
                table: "DeliverySlots");

            migrationBuilder.CreateIndex(
                name: "IX_DeliverySlots_StoreId_SlotDate_TimeFrom",
                table: "DeliverySlots",
                columns: new[] { "StoreId", "SlotDate", "TimeFrom" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DeliverySlots_StoreId_SlotDate_TimeFrom",
                table: "DeliverySlots");

            migrationBuilder.CreateIndex(
                name: "IX_DeliverySlots_StoreId_SlotDate",
                table: "DeliverySlots",
                columns: new[] { "StoreId", "SlotDate" });
        }
    }
}
