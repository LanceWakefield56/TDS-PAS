namespace BrightPAS.Setup.Install;

/// <summary>
/// 0.85.0 (ADR 0102): makes a training or test copy from the latest backup. Patient names, NHI and national ids, phone numbers, email
/// addresses, street addresses and dates of birth (moved by up to 60 days, same year) are replaced with made-up ones; outgoing interfaces
/// are switched off; screens show a "TRAINING COPY" banner. Clinical notes, letters and documents are NOT rewritten – treat the copy as
/// patient information and give it only to staff who may see the live system.
/// </summary>
public static class TrainingCopy
{
    public const string BannerKey = "training.copy";

    private static readonly string[] Family =
    [
        "Abbott", "Barker", "Carter", "Dawson", "Ellis", "Fraser", "Gibson", "Harper", "Irwin", "Jensen", "Kerr", "Lawson", "Mason", "Nolan",
        "Owens", "Parata", "Quinn", "Rangi", "Sutton", "Tane", "Upton", "Vaughan", "Walsh", "Young", "Ziegler", "Hohaia", "Ngata", "Tuhoe",
        "Faleolo", "Patel", "Singh", "Chen", "Wong", "Kumar", "Lee", "Nguyen", "Morgan", "Reid", "Stewart", "Taylor"
    ];

    private static readonly string[] Given =
    [
        "Alex", "Bailey", "Casey", "Drew", "Eden", "Frankie", "Georgia", "Harley", "Isla", "Jamie", "Kai", "Logan", "Mia", "Nikau", "Oliver",
        "Piper", "Quinn", "Riley", "Sam", "Tama", "Ula", "Vic", "Willow", "Xavier", "Yasmin", "Zoe", "Aroha", "Manaia", "Hemi", "Mere",
        "Sione", "Lupe", "Priya", "Arjun", "Mei", "Wei", "Hannah", "Jack", "Ruby", "Leo"
    ];

    private static readonly string[] Streets =
    [
        "Practice Road", "Training Street", "Example Avenue", "Sample Lane", "Learning Way", "Test Crescent", "Demo Terrace", "Pretend Place"
    ];

    private static string Values(IReadOnlyList<string> list) =>
        string.Join(",", list.Select((v, i) => $"({i},N'{v.Replace("'", "''", StringComparison.Ordinal)}')"));

    /// <summary>The scramble, run inside the copy (never the live database – <see cref="DatabaseCare.TrainingCopyAsync"/> refuses that).</summary>
    public static string ScrambleSql() => $"""
        SET NOCOUNT ON;
        -- One random seed per run; each row's choices are a fixed function of it (NEWID() per row could be re-evaluated inside joins).
        DECLARE @seed int = CHECKSUM(NEWID());
        DECLARE @f TABLE (i int PRIMARY KEY, v nvarchar(60)); INSERT @f VALUES {Values(Family)};
        DECLARE @g TABLE (i int PRIMARY KEY, v nvarchar(60)); INSERT @g VALUES {Values(Given)};
        DECLARE @s TABLE (i int PRIMARY KEY, v nvarchar(60)); INSERT @s VALUES {Values(Streets)};
        IF OBJECT_ID(N'patients.Patients') IS NOT NULL
        BEGIN
            UPDATE p SET
                FamilyName = f.v, GivenNames = g.v, PreferredName = NULL,
                FamilyNameSearch = UPPER(f.v), GivenNamesSearch = UPPER(g.v),
                NationalId = NULL,
                MobilePhone = CASE WHEN p.MobilePhone IS NULL THEN NULL ELSE N'021 000 ' + RIGHT(N'0000' + CAST(r.n % 10000 AS nvarchar(5)), 4) END,
                HomePhone = CASE WHEN p.HomePhone IS NULL THEN NULL ELSE N'03 000 ' + RIGHT(N'0000' + CAST(r.n % 10000 AS nvarchar(5)), 4) END,
                Email = CASE WHEN p.Email IS NULL THEN NULL ELSE N'patient' + CAST(r.n AS nvarchar(10)) + N'@training.invalid' END,
                AddressLine1 = CASE WHEN p.AddressLine1 IS NULL THEN NULL ELSE CAST(1 + r.n % 200 AS nvarchar(5)) + N' ' + s.v END,
                AddressLine2 = NULL,
                DateOfBirth = CASE WHEN YEAR(DATEADD(day, r.shift, p.DateOfBirth)) = YEAR(p.DateOfBirth) AND DATEADD(day, r.shift, p.DateOfBirth) <= CAST(GETDATE() AS date)
                    THEN DATEADD(day, r.shift, p.DateOfBirth) ELSE p.DateOfBirth END
            FROM patients.Patients p
            CROSS APPLY (SELECT ABS(CAST(CHECKSUM(p.Id, @seed) AS bigint)) AS a, ABS(CAST(CHECKSUM(p.Mrn, @seed, 1) AS bigint)) AS b,
                ABS(CAST(CHECKSUM(p.Id, p.Mrn, @seed) AS bigint)) % 121 - 60 AS shift, ABS(CAST(CHECKSUM(p.Id) AS bigint)) % 100000 AS n) r
            JOIN @f f ON f.i = r.a % {Family.Length}
            JOIN @g g ON g.i = r.b % {Given.Length}
            JOIN @s s ON s.i = (r.a / 7) % {Streets.Length};

            -- New NHIs in a made-up range: Z + letter + X + 4 digits (unique per patient, never a real NHI checksum).
            WITH n AS (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) - 1 AS k FROM patients.Patients WHERE Nhi IS NOT NULL)
            UPDATE p SET Nhi = N'Z' + NCHAR(65 + (n.k / 10000) % 26) + N'X' + RIGHT(N'0000' + CAST(n.k % 10000 AS nvarchar(5)), 4)
            FROM patients.Patients p JOIN n ON n.Id = p.Id;
        END
        -- Nothing leaves a training copy: outgoing and incoming interfaces off.
        IF COL_LENGTH(N'msg.Interfaces', N'IsActive') IS NOT NULL EXEC(N'UPDATE msg.Interfaces SET IsActive = 0');
        -- Banner on every screen.
        IF OBJECT_ID(N'core.Settings') IS NOT NULL
        BEGIN
            DELETE FROM core.Settings WHERE [Key] = N'{BannerKey}';
            INSERT core.Settings ([Key], [Value], [UpdatedAt], [UpdatedBy]) VALUES (N'{BannerKey}', N'on', SYSDATETIMEOFFSET(), N'Setup training-copy');
        END
        """;
}
