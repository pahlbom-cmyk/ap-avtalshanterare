namespace AP.Contracts.AccessTests.Dataverse;

/// <summary>
/// All Dataverse names in one place. NOT DECIDED: the publisher prefix and the logical names are placeholders
/// until work package 1.1 creates the tables. Change them here and nowhere else.
/// </summary>
public static class Schema
{
    public const string Prefix = "ap_";

    public const string ContractSet = Prefix + "contracts";
    public const string ContractId = Prefix + "contractid";
    public const string ContractNumber = Prefix + "number";      // primary name: neutral number (ADR-002)
    public const string ContractTitle = Prefix + "title";
    public const string ContractLevelBind = Prefix + "SensitivityLevel@odata.bind";
    public const string LevelSet = Prefix + "sensitivitylevels";
    public const string LevelNumber = Prefix + "levelnumber";
    public const string ContractLookupValue = "_" + Prefix + "contract_value";
    public const string ContractBind = Prefix + "Contract@odata.bind";

    public const string Status = Prefix + "status";              // column-secured (ADR-002)
    public const int StatusProposed = 1;
    public const int StatusApproved = 2;

    public const string ClauseSourceQuote = Prefix + "sourcequote";
    public const string DocumentLibrary = Prefix + "library";
    public const string DocumentItemId = Prefix + "itemid";
    public const string DocumentFileName = Prefix + "filename";
    public const string AuditEventSet = Prefix + "auditevents";
    public const string AuditEventDescription = Prefix + "description";

    public static string Set(ChildTable t) => Prefix + t switch
    {
        ChildTable.Version => "contractversions",
        ChildTable.Document => "documents",
        ChildTable.ContractParty => "contractparties",
        ChildTable.Clause => "clauses",
        ChildTable.ContractDate => "contractdates",
        ChildTable.Price => "prices",
        ChildTable.IndexClause => "indexclauses",
        ChildTable.Action => "actions",
        ChildTable.Reminder => "reminders",
        ChildTable.ExtractionRun => "extractionruns",
        _ => throw new ArgumentOutOfRangeException(nameof(t)),
    };

    /// <summary>Schema names used in privilege names such as prvReadap_Contract.</summary>
    public static readonly string[] ProtectedTableSchemaNames =
    [
        "ap_Contract", "ap_ContractVersion", "ap_Document", "ap_ContractParty", "ap_Clause", "ap_ContractDate",
        "ap_Price", "ap_IndexClause", "ap_Action", "ap_Reminder", "ap_ExtractionRun",
    ];

    public const string RoleNamePrefix = "AP Avtal";
    public const string AdministratorRole = "AP Avtal Avtalsadministratör";
}
