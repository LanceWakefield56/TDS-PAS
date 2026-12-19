using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FellowOakDicom;
using FellowOakDicom.Network;
using FellowOakDicom.Network.Client;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Dicom;
using BrightPAS.Modules.Pacs;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.67.0: the imaging DICOM node over the network (echo, store, find, get, MPPS, unknown callers refused) and DICOMweb (QIDO, WADO, STOW).</summary>
[Collection("fo-dicom")]
public class DicomNodeWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    private const string Pw = "correct horse battery staple";
    private const int Port = 11197;

    private async Task<HttpClient> SignInAsync(string userName, string role)
    {
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<PasUser>>();
            if (await users.FindByNameAsync(userName) is null)
            {
                var u = new PasUser { UserName = userName, DisplayName = userName };
                Assert.True((await users.CreateAsync(u, Pw)).Succeeded);
                await users.AddToRoleAsync(u, role);
            }
        }
        var c = factory.NewClient();
        await c.PostAsJsonAsync("/api/auth/login", new { userName, password = Pw });
        var begin = await (await c.PostAsJsonAsync("/api/auth/enrol/begin", new { })).Json();
        var done = await (await c.PostAsJsonAsync("/api/auth/enrol/complete", new { code = TestAuthenticator.Code(begin.GetProperty("sharedKey").GetString()!) })).Json();
        Assert.Equal("done", done.GetProperty("next").GetString());
        return c;
    }

    private async Task LicenceAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var svc = scope.ServiceProvider.GetRequiredService<LicensingService>();
        var pem = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../licensing/dev/vendor-private-key.DEVELOPMENT-ONLY.pem"));
        using var key = System.Security.Cryptography.ECDsa.Create();
        key.ImportFromPem(pem);
        var text = LicenceCodec.Sign(new LicenceDocument
        {
            LicenceId = "BP-DCM-" + Guid.NewGuid().ToString("N")[..6],
            Customer = "Test",
            Edition = "Sandbox",
            IssuedAt = DateTimeOffset.UtcNow,
            ExpiresOn = new DateOnly(2030, 1, 1),
            InstallationCode = svc.InstallationCode(await svc.StateAsync()),
            Modules = ["*"],
            GraceDays = 0,
        }, key);
        Assert.True((await svc.InstallAsync(text, "admin", null)).Ok);
    }

    private static IDicomClient Client(string ae) => DicomClientFactory.Create("127.0.0.1", Port, false, ae, "BRIGHTPAS");

    [SqlServerFact]
    public async Task Node_serves_registered_callers_and_dicomweb_works_when_on()
    {
        DicomSetupBuilder.UseServiceProvider(DicomRuntime.Shared);
        await LicenceAsync();
        var dir = Path.Combine(Path.GetTempPath(), "brightpas-dcmweb-" + Guid.NewGuid().ToString("N"));
        Patient p;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var sp = scope.ServiceProvider;
            Assert.Empty(await sp.GetRequiredService<ImagingService>().SaveSettingsAsync(new(dir, null, true), "admin"));
            var r = await sp.GetRequiredService<PatientService>().RegisterAsync(new PatientRegistration("Dicomtest", "Mere", new DateOnly(1971, 3, 9), BirthSex.Female, ConfirmedNotDuplicate: true), "reception");
            p = r.Patient!;
            var svc = sp.GetRequiredService<DicomNodeService>();
            Assert.Empty(await svc.SaveSettingsAsync(new(true, "BRIGHTPAS", Port, false, null, true, null), "admin"));
            Assert.Empty((await svc.SaveNodeAsync(new(null, "Modality", "MOD1", "127.0.0.1", 11196, false, true, true, true, true), "admin")).Errors);
        }
        PacsScpContext ctx;
        await using (var scope = factory.Services.CreateAsyncScope())
            ctx = await PacsDicomHost.ContextAsync(scope.ServiceProvider, factory.Services.GetRequiredService<IServiceScopeFactory>(), null, Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);
        using var server = DicomServerFactory.Create<PacsDicomScp>(Port, userState: ctx);
        try
        {
            var who = new DemoDicom.Patient(p.Mrn, "DICOMTEST^Mere", p.DateOfBirth, "F");
            var study = ImagingDicom.NewUid(); var series = ImagingDicom.NewUid();
            byte[] Img(int i) => DemoDicom.Xray(who, study, series, "ACC-W67", new DateOnly(2026, 11, 20), "DX", "HAND", "Right hand", i, i, 32, 24);

            // Echo and store from the registered modality.
            var echo = DicomStatus.Pending; var stored = 0;
            var c = Client("MOD1");
            await c.AddRequestAsync(new DicomCEchoRequest { OnResponseReceived = (_, r) => echo = r.Status });
            foreach (var i in new[] { 1, 2 })
                await c.AddRequestAsync(new DicomCStoreRequest(ImagingDicom.Open(Img(i))) { OnResponseReceived = (_, r) => { if (r.Status == DicomStatus.Success) stored++; } });
            await c.SendAsync();
            Assert.Equal((DicomStatus.Success, 2), (echo, stored));

            // An unknown caller is refused.
            var rejected = false;
            try { var s2 = Client("NOBODY"); await s2.AddRequestAsync(new DicomCEchoRequest()); await s2.SendAsync(); }
            catch (DicomAssociationRejectedException) { rejected = true; }
            Assert.True(rejected);

            // Study-root C-FIND.
            var found = new List<DicomDataset>();
            var fc = Client("MOD1");
            var find = DicomCFindRequest.CreateStudyQuery(patientId: p.Mrn);
            find.OnResponseReceived = (_, r) => { if (r.Status == DicomStatus.Pending) found.Add(r.Dataset); };
            await fc.AddRequestAsync(find);
            await fc.SendAsync();
            var f = Assert.Single(found);
            Assert.Equal(("ACC-W67", "2"), (f.GetString(DicomTag.AccessionNumber), f.GetString(DicomTag.NumberOfStudyRelatedInstances)));

            // C-GET brings both pictures back on the same connection.
            var got = 0; var getStatus = DicomStatus.Pending;
            var gc = Client("MOD1");
            gc.AdditionalPresentationContexts.AddRange(DicomPresentationContext.GetScpRolePresentationContextsFromStorageUids(DicomStorageCategory.Image,
                DicomTransferSyntax.ExplicitVRLittleEndian, DicomTransferSyntax.ImplicitVRLittleEndian));
            gc.OnCStoreRequest = req => { got++; return Task.FromResult(new DicomCStoreResponse(req, DicomStatus.Success)); };
            await gc.AddRequestAsync(new DicomCGetRequest(study) { OnResponseReceived = (_, r) => getStatus = r.Status });
            await gc.SendAsync();
            Assert.Equal((2, DicomStatus.Success), (got, getStatus));

            // MPPS: in progress, then completed.
            var mppsUid = new DicomUID(ImagingDicom.NewUid(), "mpps", DicomUidType.SOPInstance);
            var create = new DicomNCreateRequest(DicomUID.ModalityPerformedProcedureStep, mppsUid);
            create.Dataset = new DicomDataset { { DicomTag.Modality, "DX" } };
            create.Dataset.Add(new DicomSequence(DicomTag.ScheduledStepAttributesSequence, new DicomDataset { { DicomTag.AccessionNumber, "ACC-W67" }, { DicomTag.StudyInstanceUID, study } }));
            var set = new DicomNSetRequest(DicomUID.ModalityPerformedProcedureStep, mppsUid);
            set.Dataset = new DicomDataset { { DicomTag.PerformedProcedureStepStatus, "COMPLETED" } };
            var mc = Client("MOD1");
            var created = DicomStatus.Pending; var setDone = DicomStatus.Pending;
            create.OnResponseReceived = (_, r) => created = r.Status;
            set.OnResponseReceived = (_, r) => setDone = r.Status;
            await mc.AddRequestAsync(create);
            await mc.AddRequestAsync(set);
            await mc.SendAsync();
            Assert.Equal((DicomStatus.Success, DicomStatus.Success), (created, setDone));

            // DICOMweb for a signed-in radiologist.
            using var web = await SignInAsync("dcm.rad", DefaultRoles.Radiologist);
            var qido = await web.GetAsync($"/dicomweb/studies?PatientID={p.Mrn}");
            Assert.Equal(HttpStatusCode.OK, qido.StatusCode);
            Assert.Equal("application/dicom+json", qido.Content.Headers.ContentType!.MediaType);
            Assert.Equal(1, JsonDocument.Parse(await qido.Content.ReadAsStringAsync()).RootElement.GetArrayLength());
            var meta = await web.GetAsync($"/dicomweb/studies/{study}/metadata");
            Assert.Equal(2, JsonDocument.Parse(await meta.Content.ReadAsStringAsync()).RootElement.GetArrayLength());
            var wado = await web.GetAsync($"/dicomweb/studies/{study}");
            Assert.StartsWith("multipart/related", wado.Content.Headers.ContentType!.ToString(), StringComparison.Ordinal);
            var stow = new MultipartContent("related", "stowboundary");
            stow.Headers.ContentType!.Parameters.Add(new NameValueHeaderValue("type", "\"application/dicom\""));
            var part = new ByteArrayContent(Img(3));
            part.Headers.ContentType = new MediaTypeHeaderValue("application/dicom");
            stow.Add(part);
            var stowed = await web.PostAsync("/dicomweb/studies", stow);
            Assert.Equal(HttpStatusCode.OK, stowed.StatusCode);
            var meta3 = await web.GetAsync($"/dicomweb/studies/{study}/metadata");
            Assert.Equal(3, JsonDocument.Parse(await meta3.Content.ReadAsStringAsync()).RootElement.GetArrayLength());

            // Activity was logged; DICOMweb is gone when switched off.
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var svc = scope.ServiceProvider.GetRequiredService<DicomNodeService>();
                var ops = (await svc.ActivityAsync()).Select(a => a.Operation).ToHashSet();
                Assert.Subset(ops, new HashSet<string> { "C-ECHO", "C-STORE", "C-FIND", "C-GET", "MPPS", "STOW-RS", "ASSOCIATE" });
                Assert.Equal(MppsStatus.Completed, Assert.Single(await svc.MppsListAsync()).Status);
                Assert.Empty(await svc.SaveSettingsAsync(new(true, "BRIGHTPAS", Port, false, null, false, null), "admin"));
            }
            Assert.Equal(HttpStatusCode.NotFound, (await web.GetAsync("/dicomweb/studies")).StatusCode);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
}
