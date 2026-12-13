namespace AP.Contracts.AccessTests;

/// <summary>Test identities. They map to the test accounts ordered in docs/bestallning-it-utvecklingsmiljo.md.</summary>
public enum Actor
{
    NoGroup,            // test-avtal-ingen: no level group, no role
    Reader1,            // test-avtal-lasare1: Normal, role Reader
    Reader2,            // test-avtal-lasare2: Normal + Restricted, role Reader
    Handler1,           // test-avtal-handl1: Normal, role Handler
    Approver1,          // test-avtal-godk1: Normal, role Approver
    Approver2,          // test-avtal-godk2: Normal + Restricted, role Approver
    Admin,              // test-avtal-admin: both levels, role Contract administrator
    ExtractionService,  // application user for the extraction service
    FlowAccount,        // svc-avtal-test-flode
}

public enum Level { Normal = 1, Restricted = 2 }

/// <summary>Child tables of Contract that must follow the contract's protection (docs/datamodell.md).</summary>
public enum ChildTable { Version, Document, ContractParty, Clause, ContractDate, Price, IndexClause, Action, Reminder, ExtractionRun }

public enum Outcome { Ok, NotFound, Forbidden, Unauthenticated, Other }

/// <summary>Server response reduced to what a caller can observe.</summary>
public sealed record Response(Outcome Outcome, int Status, string? ErrorCode, string? Body)
{
    public bool IsOk => Outcome == Outcome.Ok;
    public override string ToString() => $"{Outcome} (HTTP {Status}, code {ErrorCode ?? "-"})";
}

public sealed record ContractRef(Guid Id, string Number, string Title);
public sealed record FileRef(string Library, string ItemId, string FileName);
public sealed record QueryResult(Response Response, IReadOnlyList<ContractRef> Rows);
public sealed record Reminder(string RecipientUpn, string Text);

/// <summary>Synthetic rows that every test run creates. Titles carry a unique marker so runs do not disturb each other.</summary>
public sealed record SeedData(
    string Marker,
    ContractRef Normal,            // level 1, has an extraction assignment
    ContractRef Restricted,        // level 2, has rows in every child table
    ContractRef ToReclassify,      // level 1, no extraction assignment; moved to level 2 by one test
    FileRef NormalFile,
    FileRef RestrictedFile,
    FileRef ToReclassifyFile,
    Guid ProposedValueOnNormal,    // a ContractDate with status "proposed"
    Guid ActionOnRestricted,       // an Action assigned to Approver2
    Guid AuditEvent,
    string RestrictedSecretPhrase  // a phrase that only exists in the restricted contract's title, text and file
);

/// <summary>Thrown when the target cannot perform a step yet. The test then fails; it is never reported as passed.</summary>
public sealed class TargetNotReadyException(string message) : Exception(message);
