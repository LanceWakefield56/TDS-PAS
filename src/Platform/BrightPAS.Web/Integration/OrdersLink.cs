using Microsoft.EntityFrameworkCore;
using BrightPAS.Licensing;
using BrightPAS.Modules.Lis;
using BrightPAS.Modules.Orders;
using BrightPAS.Modules.Pharmacy;
using BrightPAS.Modules.Radiology;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Integration;

/// <summary>
/// 0.69.0 (ADR 0086): sends lab, imaging and medicine orders on to the LIS, radiology and pharmacy modules when they are licensed and the
/// order's code is in that module's catalogue. Anything else stays as a requested order on the orders worklist (paper or phone).
/// </summary>
public sealed class OrdersLink(IServiceProvider sp, LicenceCache licence, OrderService orders)
{
    public async Task SendAsync(IReadOnlyList<OrdOrder> placed, string user, CancellationToken ct = default)
    {
        if (!(await orders.SettingsAsync(ct)).SendToModules) return;
        foreach (var o in placed)
        {
            if (string.IsNullOrWhiteSpace(o.Code)) continue;
            var (module, id, number, note) = o.Kind switch
            {
                OrderKind.Lab => await LabAsync(o, user, ct),
                OrderKind.Imaging => await ImagingAsync(o, user, ct),
                OrderKind.Medicine => await MedicineAsync(o, user, ct),
                _ => (null, null, null, null),
            };
            if (module is not null || note is not null) await orders.MarkSentAsync(o.Id, module, id, number, note, ct);
        }
    }

    private bool Licensed(string module) => licence.Status.AccessTo(module) == ModuleAccess.Full;

    private async Task<(string?, Guid?, string?, string?)> LabAsync(OrdOrder o, string user, CancellationToken ct)
    {
        if (!Licensed("lis")) return (null, null, null, null);
        var test = await sp.GetRequiredService<LisDbContext>().Tests.AsNoTracking().FirstOrDefaultAsync(t => t.Code == o.Code && t.IsActive, ct);
        if (test is null) return (null, null, null, $"No laboratory test with code {o.Code}.");
        var (order, errors) = await sp.GetRequiredService<LisService>().OrderAsync(new LisOrderInput(o.PatientId, [test.Id],
            o.Priority switch { OrderPriority.Stat => LisPriority.Stat, OrderPriority.Urgent => LisPriority.Urgent, _ => LisPriority.Routine },
            LisSource.Inpatient, o.Detail, user), user, ct);
        return order is null ? (null, null, null, string.Join(" ", errors)) : ("lis", order.Id, order.Number, null);
    }

    private async Task<(string?, Guid?, string?, string?)> ImagingAsync(OrdOrder o, string user, CancellationToken ct)
    {
        if (!Licensed("radiology")) return (null, null, null, null);
        var exam = await sp.GetRequiredService<RisDbContext>().Exams.AsNoTracking().FirstOrDefaultAsync(x => x.Code == o.Code && x.IsActive, ct);
        if (exam is null) return (null, null, null, $"No imaging exam with code {o.Code}.");
        var (order, errors) = await sp.GetRequiredService<RadiologyService>().OrderAsync(new BrightPAS.Modules.Radiology.OrderInput(o.PatientId, exam.Id,
            o.Priority switch { OrderPriority.Stat => BrightPAS.Modules.Radiology.Priority.Stat, OrderPriority.Urgent => BrightPAS.Modules.Radiology.Priority.Urgent, _ => BrightPAS.Modules.Radiology.Priority.Routine },
            OrderSource.Inpatient, string.IsNullOrWhiteSpace(o.Detail) ? o.Text : o.Detail, user), user, ct);
        return order is null ? (null, null, null, string.Join(" ", errors)) : ("radiology", order.Id, order.Number, null);
    }

    private async Task<(string?, Guid?, string?, string?)> MedicineAsync(OrdOrder o, string user, CancellationToken ct)
    {
        if (!Licensed("pharmacy")) return (null, null, null, null);
        var item = await sp.GetRequiredService<PharmDbContext>().Items.AsNoTracking().FirstOrDefaultAsync(x => x.Code == o.Code && x.IsActive, ct);
        if (item is null) return (null, null, null, $"No pharmacy item with code {o.Code}.");
        var (req, errors) = await sp.GetRequiredService<PharmacyService>().RequestAsync(new RequestInput(o.PatientId, item.Id, 1, o.Detail ?? o.Text,
            RequestSource.Ward, o.Priority != OrderPriority.Routine, null), user, ct);
        return req is null ? (null, null, null, string.Join(" ", errors)) : ("pharmacy", req.Id, req.Number, null);
    }
}
