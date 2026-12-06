using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Modules.Rostering;

namespace BrightPAS.Modules.Tests;

/// <summary>0.40.0: admin-editable roster roles (Scrub Nurse, Circulating Nurse…) on staff, shifts and regular shifts.</summary>
public class RosterRolesTests
{
    private static readonly DateOnly Tue = new(2026, 11, 10);

    [Fact]
    public async Task New_installations_start_with_the_tds_roster_roles_in_order()
    {
        await using var h = new ModulesHost();
        await using var s = h.Scope();
        var roles = await s.ServiceProvider.GetRequiredService<RosterService>().RolesAsync(activeOnly: true);
        Assert.Equal(["Scrub Nurse", "Circulating Nurse", "Surgeon", "Anaesthetist", "Recovery Nurse", "Anaesthetic Technician", "Specialist Nurse", "Specialist", "CSSD Technician", "Admin"],
            roles.Select(r => r.Name));
    }

    [Fact]
    public async Task Roles_can_be_added_renamed_and_retired_but_names_stay_unique()
    {
        await using var h = new ModulesHost();
        await using var s = h.Scope();
        var svc = s.ServiceProvider.GetRequiredService<RosterService>();
        var (hca, e1) = await svc.SaveRoleAsync(new(null, "Health Care Assistant", 0, true), "mgr");
        Assert.Empty(e1);
        Assert.True(hca!.SortOrder > 100); // added at the end
        var (_, dup) = await svc.SaveRoleAsync(new(null, "Scrub Nurse", 0, true), "mgr");
        Assert.Contains("already", dup.Single());
        var (_, blank) = await svc.SaveRoleAsync(new(null, " ", 0, true), "mgr");
        Assert.Single(blank);
        var (renamed, e2) = await svc.SaveRoleAsync(new(hca.Id, "Healthcare Assistant", hca.SortOrder, false), "mgr");
        Assert.Empty(e2);
        Assert.False(renamed!.IsActive);
        Assert.DoesNotContain(await svc.RolesAsync(activeOnly: true), r => r.Id == hca.Id);
        Assert.Contains(await svc.RolesAsync(activeOnly: false), r => r.Name == "Healthcare Assistant");
    }

    [Fact]
    public async Task A_new_shift_takes_the_staff_members_usual_role_unless_another_is_chosen()
    {
        await using var h = new ModulesHost();
        await using var s = h.Scope();
        var svc = s.ServiceProvider.GetRequiredService<RosterService>();
        var (claire, _) = await svc.SaveStaffAsync(new(null, "Claire", StaffRole.Nurse, null, null, 40, null, true, DefaultRosterRoleId: DefaultRosterRoles.ScrubNurse), "mgr");
        var usual = await svc.SaveShiftAsync(new(null, claire!.Id, Tue, false, new(7, 30), new(16, 0), 30, "Theatre 1", false, null), "mgr");
        var other = await svc.SaveShiftAsync(new(null, claire.Id, Tue.AddDays(1), false, new(7, 30), new(16, 0), 30, "Recovery", false, null, RosterRoleId: DefaultRosterRoles.RecoveryNurse), "mgr");
        var shifts = await svc.ShiftsAsync(Tue, Tue.AddDays(1), claire.Id);
        Assert.Equal("Scrub Nurse", shifts.Single(x => x.Id == usual.Shift!.Id).RosterRole);
        Assert.Equal("Recovery Nurse", shifts.Single(x => x.Id == other.Shift!.Id).RosterRole);

        // A retired role cannot be put on a shift; an unknown default role is refused on the staff record.
        var (retired, _) = await svc.SaveRoleAsync(new(null, "Theatre Orderly", 0, false), "mgr");
        var bad = await svc.SaveShiftAsync(new(null, claire.Id, Tue.AddDays(2), false, new(7, 30), new(16, 0), 30, null, false, null, RosterRoleId: retired!.Id), "mgr");
        Assert.Null(bad.Shift);
        Assert.Contains("current roster role", bad.Errors.Single());
        var (_, errs) = await svc.SaveStaffAsync(new(null, "Bo", StaffRole.Nurse, null, null, null, null, true, DefaultRosterRoleId: Guid.NewGuid()), "mgr");
        Assert.Contains("roster role", errs.Single());
    }

    [Fact]
    public async Task Regular_shifts_carry_their_role_into_the_roster()
    {
        await using var h = new ModulesHost();
        await using var s = h.Scope();
        var svc = s.ServiceProvider.GetRequiredService<RosterService>();
        var (lee, _) = await svc.SaveStaffAsync(new(null, "Lee", StaffRole.Cssd, null, null, 40, null, true, DefaultRosterRoleId: DefaultRosterRoles.CssdTechnician), "mgr");
        var (pat, _) = await svc.SaveStaffAsync(new(null, "Pat", StaffRole.Nurse, null, null, 24, null, true), "mgr");
        Assert.Empty(await svc.SaveTemplateAsync(new(null, lee!.Id, DayOfWeek.Tuesday, false, new(7, 30), new(16, 0), 30, "CSSD", 1, Tue, null, true), "mgr"));
        Assert.Empty(await svc.SaveTemplateAsync(new(null, pat!.Id, DayOfWeek.Tuesday, false, new(7, 30), new(16, 0), 30, "Theatre 1", 1, Tue, null, true, RosterRoleId: DefaultRosterRoles.CirculatingNurse), "mgr"));
        var (created, _) = await svc.GenerateAsync(Tue, Tue, "mgr");
        Assert.Equal(2, created);
        var day = await svc.ShiftsAsync(Tue, Tue, null);
        Assert.Equal("CSSD Technician", day.Single(x => x.StaffId == lee.Id).RosterRole);
        Assert.Equal("Circulating Nurse", day.Single(x => x.StaffId == pat.Id).RosterRole);
    }
}
