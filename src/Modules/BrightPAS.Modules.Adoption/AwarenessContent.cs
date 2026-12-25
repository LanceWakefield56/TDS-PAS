namespace BrightPAS.Modules.Adoption;

/// <summary>Returned by AwarenessContent.Find, and passed to AdoptionEndpoints.LessonView.</summary>
public sealed record Lesson(string Key, string Title, int Minutes, string Summary, IReadOnlyList<string> Points, IReadOnlyList<Question> Questions);

/// <summary>A practice phishing message: what staff receive, and what it should have taught them when they open it.</summary>
public sealed record PracticeTemplate(string Key, string Name, string Subject, string Body, IReadOnlyList<string> Clues);

/// <summary>
/// Built-in security awareness lessons (0.79.0, ADR 0096). Short, plain and practical: it only takes one person
/// clicking the wrong link to let an attacker in, so every staff member does these and refreshes them yearly.
/// </summary>
public static class AwarenessContent
{
    public static readonly IReadOnlyList<Lesson> Lessons =
    [
        new("phishing", "Spotting fake emails", 4, "Most attacks on hospitals start with one email that tricks one person.",
        [
            "Check who really sent it: the name can say \"IT Support\" or your manager, but look at the address after the @.",
            "Be suspicious of hurry and pressure: \"your account closes today\", \"urgent invoice\", \"the CEO needs this now\".",
            "Hover over a link before clicking: if the address it shows is not one you know, don't click.",
            "Unexpected attachments – invoices, parcels, voicemails, shared documents – are the most common trap. Ask first.",
            "Nobody genuine will ever ask for your password or sign-in code by email.",
            "If in doubt, press \"Report something suspicious\" in BrightPAS. Reporting a real one fast protects everyone.",
        ],
        [
            new("An email from \"IT Support\" says your mailbox is full and asks you to sign in through a link. What do you do?", ["Sign in quickly so you don't lose email", "Report it and don't click the link", "Forward it to colleagues to warn them"], 1),
            new("Which of these is the strongest warning sign?", ["The email uses your first name", "It pressures you to act within the hour", "It has a company logo"], 1),
            new("A supplier you know emails new bank details for their invoices. What is the safe step?", ["Update the details in finance", "Phone the supplier on a number you already have to check", "Reply to the email to confirm"], 1),
        ]),
        new("links", "Dodgy links and fake sign-in pages", 3, "A fake sign-in page can look exactly like the real one.",
        [
            "Only sign in to BrightPAS from the address your hospital gave you, or from your bookmark – never from a link in an email or text.",
            "Look at the address bar: brightpas.example.org.evil.com is NOT your hospital; what matters is the part just before the first single /.",
            "A padlock only means the connection is private, not that the site is genuine.",
            "Shortened links (bit.ly and similar) hide where they go – treat them as suspicious.",
            "BrightPAS warns you when a link leaves BrightPAS. Read the warning before you continue.",
        ],
        [
            new("Which address is safe to sign in to (your hospital uses brightpas.hospital.nz)?", ["brightpas.hospital.nz.login-check.com", "https://brightpas.hospital.nz/", "brightpas-hospital.nz"], 1),
            new("A site shows a padlock. Does that prove it's genuine?", ["Yes", "No – it only means the connection is encrypted"], 1),
            new("You clicked a link and typed your password into a page that then showed an error. What now?", ["Nothing – it was an error", "Change your password now and tell IT straight away", "Try again"], 1),
        ]),
        new("phone", "Phone calls and text scams", 3, "Attackers phone and text too – they sound friendly and in a hurry.",
        [
            "IT will never phone or text you to ask for your password or the six-digit code from your authenticator app.",
            "Callers may know your name, your manager's name and the hospital's systems – that doesn't make them genuine.",
            "If a caller asks you to install something, open a website or read out a code: hang up and call IT on the number you know.",
            "Patient information is only given out by phone after checking who the caller is, following your hospital's process.",
            "Text messages with links (parcel, bank, tax refund, \"your account is locked\") are scams far more often than not.",
        ],
        [
            new("Someone phones saying they are from IT and need the code from your authenticator app to fix your account. What do you do?", ["Read it out – they're from IT", "Refuse, hang up and report it", "Give them yesterday's code instead"], 1),
            new("A caller knows your manager's name. Does that make them genuine?", ["Yes", "No"], 1),
            new("A text says your BrightPAS account is locked with a link to unlock it. What do you do?", ["Click the link", "Report it; open BrightPAS the usual way to check"], 1),
        ]),
        new("usb", "USB sticks, attachments and downloads", 3, "Files can carry the programs that lock up a hospital's computers.",
        [
            "Never plug in a USB stick you found, were sent, or were given at an event. Hand it to IT.",
            "Don't open Office documents that ask you to \"enable content\" or \"enable macros\".",
            "Only install software that IT has approved – no free tools, browser add-ons or games on work computers.",
            "Patient files leave BrightPAS only as password-protected exports – keep the password separate from the file.",
        ],
        [
            new("You find a USB stick in the car park labelled \"Salaries 2026\". What do you do?", ["Plug it in to find the owner", "Hand it to IT without plugging it in"], 1),
            new("A document says \"Enable content to view this invoice\". What do you do?", ["Enable content", "Close it and report it"], 1),
            new("How should a password for a protected export be shared?", ["In the same email as the file", "Separately – by phone or text to a known number"], 1),
        ]),
        new("passwords", "Passwords and sign-in codes", 3, "Your password and phone code are the keys to patient records.",
        [
            "Use a long passphrase (three or four unrelated words) that you use nowhere else.",
            "Never share your password or sign in for someone else – everything you do in BrightPAS is recorded against your name.",
            "Your six-digit code is only ever typed into BrightPAS itself. Nobody else needs it.",
            "If you think someone knows your password, change it now and tell IT. That is never a nuisance.",
            "Sign out or lock the screen (Windows key + L) whenever you walk away.",
        ],
        [
            new("A colleague asks to use your sign-in because theirs is locked. What do you say?", ["Yes, just this once", "No – they should call IT to unlock theirs"], 1),
            new("Which is the best password?", ["Summer2026!", "kettle orbit pumpkin velvet", "Tasman1"], 1),
            new("Who may ask for your six-digit sign-in code?", ["IT support", "Your manager", "Nobody – only BrightPAS's sign-in screen"], 2),
        ]),
        new("physical", "Tailgating, screens and paper", 2, "Not every attack comes through a computer.",
        [
            "Don't hold secure doors open for people you don't know – ask who they're visiting and take them to reception.",
            "Lock your screen when you step away, even for a minute.",
            "Patient lists and labels go in the secure shredding bin, never the normal rubbish.",
            "Challenge politely, or tell security: a hi-vis vest or lanyard is easy to fake.",
        ],
        [
            new("Someone in a contractor's vest follows you through a swipe-card door. What do you do?", ["Let them through – they look busy", "Ask who they're here to see and take them to reception"], 1),
            new("Where do printed patient lists go when you're done?", ["Recycling bin", "Secure shredding bin"], 1),
            new("You're leaving your desk for two minutes. What do you do?", ["Nothing", "Lock the screen (Windows key + L)"], 1),
        ]),
        new("report", "Report it fast – no blame", 2, "Reporting quickly is the single most useful thing you can do.",
        [
            "Clicked something odd, typed your password somewhere strange, or lost a phone or laptop? Report it immediately.",
            "Use \"Report something suspicious\" at the top of BrightPAS, or call IT. Minutes matter.",
            "You won't be in trouble for reporting – the danger is in staying quiet.",
            "If a computer starts behaving strangely (files renamed, ransom message): unplug its network cable, leave it switched on, and call IT.",
        ],
        [
            new("You clicked a link in an email and now think it was a fake. What do you do?", ["Wait and see", "Report it straight away"], 1),
            new("Your screen shows a message demanding payment to unlock files. First step?", ["Pay it", "Unplug the network cable, leave it on, call IT"], 1),
            new("Will you be disciplined for reporting your own mistake?", ["Yes", "No – reporting quickly is what we want"], 1),
        ]),
    ];

    public static Lesson? Find(string key) => Lessons.FirstOrDefault(l => string.Equals(l.Key, key, StringComparison.Ordinal));

    /// <summary>Practice phishing emails. Plain text; {link} and {code} are filled in per person. No real brand names.</summary>
    public static readonly IReadOnlyList<PracticeTemplate> Templates =
    [
        new("mailbox", "Mailbox full", "Action required: your mailbox is 98% full",
            "Your mailbox has reached its limit and new mail will be rejected from today.\n\nKeep your messages by confirming your account here:\n{link}\n\nIT Service Desk\nRef: {code}",
            ["It came from an address outside the hospital.", "It pushes you to act today.", "IT never asks you to sign in from an email link."]),
        new("parcel", "Parcel delivery", "We missed you – parcel waiting",
            "We tried to deliver a parcel addressed to you at work. Choose a new delivery time here (small fee applies):\n{link}\n\nRef: {code}",
            ["You weren't expecting a parcel.", "Asking for a small fee is a classic trick to steal card details.", "The link goes somewhere other than a courier you know."]),
        new("invoice", "Unpaid invoice", "Overdue invoice #48213 – final notice",
            "Please find the overdue invoice attached. Payment must be made within 24 hours to avoid collection.\n\nView invoice: {link}\n\nAccounts Receivable\nRef: {code}",
            ["Pressure and threats (\"final notice\", \"24 hours\").", "Invoices go to finance, not to you personally.", "An unknown sender with a link to \"view\" a document."]),
        new("payroll", "Payroll update", "Update your bank details before Friday's pay run",
            "Payroll is moving to a new system. Staff who don't confirm their bank details by Thursday will be paid late.\n\nConfirm here: {link}\n\nPayroll Team\nRef: {code}",
            ["Payroll changes are announced by your manager, not by a link.", "A deadline designed to make you hurry.", "Bank details are never confirmed through an email link."]),
    ];

    public static PracticeTemplate? Template(string key) => Templates.FirstOrDefault(t => string.Equals(t.Key, key, StringComparison.Ordinal));
}
