namespace BrightPAS.Modules.Quality;

/// <summary>A clause list that comes with BrightPAS. Lines are "number|short description".</summary>
public sealed record StarterStandard(string Key, string Code, string Name, string Lines)
{
    /// <summary>The list as (number, description) pairs.</summary>
    public IReadOnlyList<(string Number, string Description)> Clauses { get; } =
        [.. Lines.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(l => l.Split('|', 2)).Select(p => (p[0].Trim(), p[1].Trim()))];
}

/// <summary>
/// Starter clause lists (0.92.0, ADR 0109). COPYRIGHT RULE: the wording of a standard must never be put here. Each line is the clause number and
/// a short description written by us; hospitals buy their own copies. The lists are a starting point, checked against public summaries in
/// December 2026 – the hospital checks them against its own copy, and can change any description or bring in its own list as a CSV.
/// ISO 9001 and ISO 14001 have both the 2015 and the 2026 editions, because certificates to the 2015 editions stay valid during the changeover.
/// </summary>
public static class StarterStandards
{
    private const string Quality9001 = """
        4.1|What inside and outside the organisation affects quality
        4.2|What interested parties need from us
        4.3|What our quality system covers
        4.4|Our processes and how they fit together
        5.1|Leaders take responsibility and keep the focus on patients and customers
        5.2|Quality policy
        5.3|Who is responsible for what
        6.1|Risks and opportunities, and what we do about them
        6.2|Quality goals and plans to reach them
        6.3|Changes are planned
        7.1.1|Enough resources
        7.1.2|Enough people
        7.1.3|Buildings, equipment and IT
        7.1.4|A suitable place to work
        7.1.5|Measuring equipment is fit for use and calibrated
        7.1.6|Know-how is kept and shared
        7.2|People are competent
        7.3|People know the policy, the goals and their part in them
        7.4|Communication inside and outside
        7.5|Documents and records are controlled
        8.1|Day-to-day work is planned and controlled
        8.2|Finding out and agreeing what customers need
        8.3|Designing new services
        8.4|Suppliers and contractors are controlled
        8.5.1|Services are delivered under control
        8.5.2|Things can be identified and traced
        8.5.3|Looking after property that belongs to others
        8.5.4|Keeping things in good condition until used
        8.5.5|What we do after the service is delivered
        8.5.6|Changes to services are controlled
        8.6|Checks before release
        8.7|Dealing with things that don't meet requirements
        9.1|Measuring, customer satisfaction and using the results
        9.2|Internal audits
        9.3|Management review
        """;

    private const string Environment14001 = """
        4.1|What inside and outside the organisation affects our environmental work
        4.2|What interested parties need from us
        4.3|What our environmental system covers
        4.4|The environmental system itself
        5.1|Leaders take responsibility
        5.2|Environmental policy
        5.3|Who is responsible for what
        6.1.1|Planning for risks and opportunities
        6.1.2|How our work affects the environment
        6.1.3|Laws and other duties we must meet
        6.2|Environmental goals and plans to reach them
        7.1|Enough resources
        7.2|People are competent
        7.3|People know the policy and their part in it
        7.4|Communication inside and outside
        7.5|Documents and records are controlled
        8.1|Day-to-day work is planned and controlled
        8.2|Ready for environmental emergencies
        9.1.1|Measuring environmental performance
        9.1.2|Checking we meet our legal duties
        9.2|Internal audits
        9.3|Management review
        """;

    public static readonly IReadOnlyList<StarterStandard> All =
    [
        new("ngapaerewa", "NZS 8134:2021", "Ngā Paerewa Health and disability services standard", """
            1.1|Māori health and wellbeing: working under Te Tiriti o Waitangi
            1.2|Pacific peoples' health and wellbeing
            1.3|People know and can use their rights
            1.4|Respect, privacy and dignity
            1.5|Protection from abuse and neglect
            1.6|Clear, effective communication
            1.7|Informed choice and consent
            1.8|Complaints are welcomed and resolved fairly
            2.1|Governance: leaders are accountable for safe, fair care
            2.2|Quality improvement and risk management
            2.3|Services are managed with enough skilled staff
            2.4|Staff are recruited, trained and supported
            2.5|Health information is accurate, secure and private
            3.1|Fair entry to the service, and clear reasons when declined
            3.2|Assessment, planning and care with the person
            3.3|Activities that suit the person
            3.4|Medicines are managed safely
            3.5|Food and nutrition
            3.6|Safe transfer and discharge
            4.1|Buildings, equipment and surroundings are safe
            4.2|Emergencies and security
            5.1|Governance of infection prevention and antimicrobial use
            5.2|Infection prevention programme and putting it into practice
            5.3|Antimicrobial stewardship programme
            5.4|Surveillance of infections from health care
            5.5|Clean environment, laundry and waste
            6.1|Working towards no restraint
            6.2|Any restraint is safe, a last resort and recorded
            6.3|Restraint use is reviewed for quality
            6.4|Seclusion
            """),
        new("iso9001-2015", "ISO 9001:2015", "Quality management systems", Quality9001 + "\n" + """
            10.1|Looking for ways to improve
            10.2|Fixing problems and stopping them happening again
            10.3|Always improving the quality system
            """),
        new("iso9001-2026", "ISO 9001:2026", "Quality management systems", Quality9001.Replace("6.1|Risks and opportunities, and what we do about them", "6.1.1|Finding our risks and opportunities\n6.1.2|What we do about risks\n6.1.3|What we do about opportunities", StringComparison.Ordinal)
            .Replace("5.1|Leaders take responsibility and keep the focus on patients and customers", "5.1|Leaders take responsibility, and build a quality culture and ethical behaviour", StringComparison.Ordinal) + "\n" + """
            10.1|Always improving
            10.2|Fixing problems and stopping them happening again
            """),
        new("iso27001", "ISO/IEC 27001:2022", "Information security management systems", """
            4.1|What inside and outside the organisation affects information security
            4.2|What interested parties need from us
            4.3|What our security system covers
            4.4|The security system itself
            5.1|Leaders take responsibility
            5.2|Information security policy
            5.3|Who is responsible for what
            6.1.1|Planning for risks and opportunities
            6.1.2|How security risks are assessed
            6.1.3|How security risks are treated, with a statement of applicability
            6.2|Security goals and plans to reach them
            6.3|Changes are planned
            7.1|Enough resources
            7.2|People are competent
            7.3|People know the policy and their part in it
            7.4|Communication inside and outside
            7.5|Documents and records are controlled
            8.1|Day-to-day work is planned and controlled
            8.2|Risk assessments are done
            8.3|Risk treatment is carried out
            9.1|Measuring and checking security
            9.2|Internal audits
            9.3|Management review
            10.1|Always improving
            10.2|Fixing problems and stopping them happening again
            A.5.1|Security policies
            A.5.2|Security roles
            A.5.3|Duties split between people
            A.5.4|Managers expect secure behaviour
            A.5.5|Contact with authorities
            A.5.6|Contact with security groups
            A.5.7|Keeping up with threats
            A.5.8|Security in projects
            A.5.9|List of information and equipment
            A.5.10|Rules for using them
            A.5.11|Equipment returned when people leave
            A.5.12|Classifying information
            A.5.13|Labelling information
            A.5.14|Sending information safely
            A.5.15|Rules for who gets access
            A.5.16|Managing identities
            A.5.17|Passwords and other sign-in details
            A.5.18|Giving, reviewing and removing access
            A.5.19|Security with suppliers
            A.5.20|Security in supplier contracts
            A.5.21|Security along the technology supply chain
            A.5.22|Checking suppliers and their changes
            A.5.23|Using cloud services safely
            A.5.24|Ready to handle security incidents
            A.5.25|Deciding what is an incident
            A.5.26|Responding to incidents
            A.5.27|Learning from incidents
            A.5.28|Collecting evidence
            A.5.29|Security during disruption
            A.5.30|Technology ready for continuity
            A.5.31|Laws, rules and contracts
            A.5.32|Respecting intellectual property
            A.5.33|Protecting records
            A.5.34|Privacy of personal information
            A.5.35|Independent security reviews
            A.5.36|Following our own rules
            A.5.37|Written operating procedures
            A.6.1|Checks before hiring
            A.6.2|Security in employment agreements
            A.6.3|Security awareness and training
            A.6.4|Disciplinary process
            A.6.5|Duties after someone leaves or changes role
            A.6.6|Confidentiality agreements
            A.6.7|Working away from the site
            A.6.8|Staff report security events
            A.7.1|Secure site boundary
            A.7.2|Controlled entry
            A.7.3|Secure offices and rooms
            A.7.4|Watching the premises
            A.7.5|Fire, flood and other physical threats
            A.7.6|Working in secure areas
            A.7.7|Clear desks and screens
            A.7.8|Where equipment is placed
            A.7.9|Equipment used off site
            A.7.10|Storage media
            A.7.11|Power and other utilities
            A.7.12|Safe cabling
            A.7.13|Equipment is maintained
            A.7.14|Safe disposal or re-use of equipment
            A.8.1|Laptops, phones and other user devices
            A.8.2|Administrator rights
            A.8.3|Limiting access to information
            A.8.4|Access to source code
            A.8.5|Secure sign-in
            A.8.6|Enough capacity
            A.8.7|Protection from malware
            A.8.8|Fixing technical weaknesses
            A.8.9|Controlled configuration
            A.8.10|Deleting information
            A.8.11|Masking data
            A.8.12|Stopping data leaks
            A.8.13|Backups
            A.8.14|Spare capacity if something fails
            A.8.15|Logs
            A.8.16|Monitoring for unusual activity
            A.8.17|Clocks agree
            A.8.18|Powerful system tools are restricted
            A.8.19|Installing software on live systems
            A.8.20|Network security
            A.8.21|Security of network services
            A.8.22|Networks kept apart
            A.8.23|Web filtering
            A.8.24|Encryption
            A.8.25|Secure development
            A.8.26|Security needs of applications
            A.8.27|Secure design principles
            A.8.28|Secure coding
            A.8.29|Security testing
            A.8.30|Outsourced development
            A.8.31|Development, test and live kept apart
            A.8.32|Changes are controlled
            A.8.33|Test data
            A.8.34|Systems protected during audits
            """),
        new("iso15189", "ISO 15189:2022", "Medical laboratories", """
            4.1|Fair, unbiased work
            4.2|Confidentiality
            4.3|What the laboratory owes patients
            5.1|Legal entity
            5.2|Laboratory director
            5.3|What the laboratory does
            5.4|Structure and authority
            5.5|Goals and policies
            5.6|Risk management
            6.1|Enough resources
            6.2|Staff: competence, authority, training and records
            6.3|Rooms and working conditions
            6.4|Equipment
            6.5|Calibration and traceable measurements
            6.6|Reagents and consumables
            6.7|Agreements with users and point-of-care operators
            6.8|Outside suppliers and referral laboratories
            7.1|Work processes and their risks
            7.2|Before testing: requests, collection, transport and receipt
            7.3|Testing: methods, uncertainty, reference ranges and quality control
            7.4|After testing: reports, critical results and keeping samples
            7.5|Work that doesn't meet requirements
            7.6|Data and information systems
            7.7|Complaints
            7.8|Continuity and emergencies
            8.1|The management system
            8.2|System documents
            8.3|Document control
            8.4|Record control
            8.5|Risks and chances to improve
            8.6|Improvement and feedback
            8.7|Problems and corrective action
            8.8|Quality indicators and internal audits
            8.9|Management review
            A|Point-of-care testing: extra requirements
            """),
        new("iso13485", "ISO 13485:2016", "Medical devices: quality management systems", """
            4.1|The quality system, including outsourced work and software
            4.2.1|What must be documented
            4.2.2|Quality manual
            4.2.3|Medical device file
            4.2.4|Document control
            4.2.5|Record control
            5.1|Leaders take responsibility
            5.2|Customer focus
            5.3|Quality policy
            5.4|Quality goals and planning
            5.5|Responsibility, authority and communication
            5.6|Management review
            6.1|Enough resources
            6.2|People are competent
            6.3|Buildings, equipment and maintenance
            6.4|Working conditions and contamination control
            7.1|Planning the product, with risk management
            7.2|Customer requirements
            7.3|Design and development
            7.4|Purchasing and suppliers
            7.5.1|Controlled production and service
            7.5.2|Cleanliness of product
            7.5.3|Installation
            7.5.4|Servicing
            7.5.5|Sterile devices: extra records
            7.5.6|Proving processes work
            7.5.7|Proving sterilisation and sterile barriers work
            7.5.8|Identification
            7.5.9|Traceability
            7.5.10|Customer property
            7.5.11|Preserving the product
            7.6|Measuring equipment
            8.1|Planning checks and improvement
            8.2.1|Feedback
            8.2.2|Complaints
            8.2.3|Reporting to regulators
            8.2.4|Internal audits
            8.2.5|Checking processes
            8.2.6|Checking the product
            8.3|Product that doesn't meet requirements
            8.4|Using the data
            8.5.1|Improvement
            8.5.2|Corrective action
            8.5.3|Preventive action
            """),
        new("iso14001-2015", "ISO 14001:2015", "Environmental management systems", Environment14001 + "\n" + """
            6.1.4|Acting on what we planned
            10.1|Looking for ways to improve
            10.2|Fixing problems and stopping them happening again
            10.3|Always improving
            """),
        new("iso14001-2026", "ISO 14001:2026", "Environmental management systems", Environment14001 + "\n" + """
            6.1.4|What we do about risks and opportunities
            6.1.5|Acting on what we planned
            6.3|Changes are planned
            10.1|Always improving
            10.2|Fixing problems and stopping them happening again
            """),
        new("iso45001", "ISO 45001:2018", "Occupational health and safety", """
            4.1|What inside and outside the organisation affects health and safety
            4.2|What workers and others need from us
            4.3|What our safety system covers
            4.4|The safety system itself
            5.1|Leaders take responsibility
            5.2|Health and safety policy
            5.3|Who is responsible for what
            5.4|Workers are consulted and take part
            6.1.1|Planning for risks and opportunities
            6.1.2|Finding hazards and assessing risks
            6.1.3|Laws and other duties we must meet
            6.1.4|Acting on what we planned
            6.2|Safety goals and plans to reach them
            7.1|Enough resources
            7.2|People are competent
            7.3|People know the policy, the hazards and their part
            7.4|Communication inside and outside
            7.5|Documents and records are controlled
            8.1.1|Day-to-day work is planned and controlled
            8.1.2|Removing hazards and lowering risks
            8.1.3|Changes are managed
            8.1.4|Buying, contractors and outsourcing
            8.2|Ready for emergencies
            9.1.1|Measuring safety performance
            9.1.2|Checking we meet our legal duties
            9.2|Internal audits
            9.3|Management review
            10.1|Looking for ways to improve
            10.2|Incidents, problems and corrective action
            10.3|Always improving
            """),
        new("iso22301", "ISO 22301:2019", "Business continuity", """
            4.1|What inside and outside the organisation affects continuity
            4.2|What interested parties and the law need from us
            4.3|What our continuity system covers
            4.4|The continuity system itself
            5.1|Leaders take responsibility
            5.2|Continuity policy
            5.3|Who is responsible for what
            6.1|Risks and opportunities
            6.2|Continuity goals and plans to reach them
            6.3|Changes are planned
            7.1|Enough resources
            7.2|People are competent
            7.3|People know their part in a disruption
            7.4|Communication inside and outside
            7.5|Documents and records are controlled
            8.1|Day-to-day work is planned and controlled
            8.2|What a disruption would do, and the risks
            8.3|Ways to keep going
            8.4|Continuity plans and procedures
            8.5|Exercises
            8.6|Checking that plans still work
            9.1|Measuring and checking
            9.2|Internal audits
            9.3|Management review
            10.1|Fixing problems and stopping them happening again
            10.2|Always improving
            """),
    ];
}
