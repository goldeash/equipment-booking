using System.Net;
using System.Net.Http.Json;
using EquipmentBooking.Api.IntegrationTests.Infrastructure;
using EquipmentBooking.Application.Catalogue;
using EquipmentBooking.Application.Common.Paging;
using EquipmentBooking.Application.Maintenance;
using Shouldly;

namespace EquipmentBooking.Api.IntegrationTests;

public sealed class CatalogueAvailabilityTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task An_item_whose_every_day_is_taken_has_no_free_dates_and_goes_last()
    {
        var employee = await Factory.SignInAsync(TestData.Employee);
        var admin = await Factory.SignInAsync(TestData.Administrator);
        var fullyTaken = Data.CheapItemIds[28];
        var freeLater = Data.CheapItemIds[29];
        (await BookAsync(employee, fullyTaken, Today, Today.AddDays(3))).StatusCode.ShouldBe(HttpStatusCode.Created);
        var openMaintenance = new CreateMaintenanceRequest("repair", Today.AddDays(4), null, true, "Waiting for spare parts", false);
        (await admin.PostAsJsonAsync($"/api/v1/equipment/{fullyTaken}/maintenance-records", openMaintenance, Cancellation))
            .StatusCode.ShouldBe(HttpStatusCode.Created);
        (await BookAsync(employee, freeLater, Today, Today.AddDays(2))).StatusCode.ShouldBe(HttpStatusCode.Created);

        var takenDetails = await ReadAsync<EquipmentDetails>(await employee.GetAsync($"/api/v1/equipment/{fullyTaken}", Cancellation));
        var laterDetails = await ReadAsync<EquipmentDetails>(await employee.GetAsync($"/api/v1/equipment/{freeLater}", Cancellation));
        var list = await ReadAsync<PagedResult<EquipmentListItem>>(await employee.GetAsync(
            $"/api/v1/equipment?categoryId={Data.CheapCategoryId}&pageSize=100", Cancellation));

        takenDetails.Status.ShouldBe("no_free_dates");
        laterDetails.Status.ShouldBe("available");
        var positions = list.Items.Select((item, index) => (item, index)).ToList();
        var takenPosition = positions.Single(entry => entry.item.Id == fullyTaken);
        takenPosition.item.Status.ShouldBe("no_free_dates");
        positions.Where(entry => entry.item.Status == "available").ShouldAllBe(entry => entry.index < takenPosition.index);
    }
}
