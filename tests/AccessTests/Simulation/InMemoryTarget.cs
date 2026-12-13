namespace AP.Contracts.AccessTests.Simulation;

/// <summary>
/// Deliberate weaknesses that can be switched on in the simulator. Each one should make at least one test fail.
/// Used to prove that the tests can tell a protected system from an unprotected one.
/// </summary>
[Flags]
public enum Defect : long
{
    None = 0,
    NoGroupSeesNormal = 1L << 0,
    ListIgnoresLevel = 1L << 1,
    SearchIgnoresLevel = 1L << 2,
    CountIgnoresLevel = 1L << 3,
    DirectIdIgnoresLevel = 1L << 4,
    ChildRowsIgnoreLevel = 1L << 5,
    DeniedResponseLeaksDetails = 1L << 6,
    FileLinkIgnoresLevel = 1L << 7,
    FileSearchIgnoresLevel = 1L << 8,
    ExtractionCanApprove = 1L << 9,
    ExtractionReadsUnassigned = 1L << 10,
    FlowReadsText = 1L << 11,
    ReclassifyKeepsRowAccess = 1L << 12,
    ReclassifyLeavesFile = 1L << 13,
    ReaderRoleHasOrgRead = 1L << 14,
    AuditEventMutable = 1L << 15,
    ReconciliationBlind = 1L << 16,
    AssignToUnauthorizedAllowed = 1L << 17,
    ReminderLeaksContent = 1L << 18,
    AnonymousAllowed = 1L << 19,
    ExpiredSessionAllowed = 1L << 20,
    NonApproverCanApprove = 1L << 21,
    All = (1L << 22) - 1,
}

/// <summary>
/// In-memory model of the rules in ADR-002. It is NOT the system. It exists so the tests can be run
/// before the environment exists: with all defects on they must fail, with none they must pass.
/// </summary>
public sealed class InMemoryTarget(Defect defects) : IAccessTarget
{
    private sealed class Contract
    {
        public required ContractRef Ref;
        public Level Level;
        public string Text = "";
        public Dictionary<ChildTable, int> Children = new();
    }
    private sealed record StoredFile(FileRef Ref, Guid ContractId, string Content);

    private static readonly Dictionary<Actor, (Level[] Levels, string Role)> Actors = new()
    {
        [Actor.NoGroup] = ([], ""),
        [Actor.Reader1] = ([Level.Normal], "Reader"),
        [Actor.Reader2] = ([Level.Normal, Level.Restricted], "Reader"),
        [Actor.Handler1] = ([Level.Normal], "Handler"),
        [Actor.Approver1] = ([Level.Normal], "Approver"),
        [Actor.Approver2] = ([Level.Normal, Level.Restricted], "Approver"),
        [Actor.Admin] = ([Level.Normal, Level.Restricted], "ContractAdministrator"),
        [Actor.ExtractionService] = ([], "ExtractionService"),
        [Actor.FlowAccount] = ([], "FlowAccount"),
    };

    private readonly Dictionary<Guid, Contract> _contracts = new();
    private readonly List<StoredFile> _files = new();
    private readonly Dictionary<Guid, (Guid ContractId, bool Approved)> _values = new();
    private readonly Dictionary<Guid, (Guid ContractId, Actor Owner)> _actions = new();
    private readonly HashSet<Guid> _extractionAssignments = new();
    private readonly HashSet<Guid> _auditEvents = new();
    private readonly HashSet<string> _reconciliationFindings = new();

    private bool Has(Defect d) => (defects & d) != 0;

    public string Name => defects == Defect.None ? "simulator (reference model)" : $"simulator with defects: {defects}";
    public bool IsRealEnvironment => false;
    public string AdministratorRoleName => "ContractAdministrator";
    public string UpnOf(Actor actor) => $"{actor.ToString().ToLowerInvariant()}@sim.example";

    public Task<SeedData> SeedAsync()
    {
        var marker = "SIM-" + Guid.NewGuid().ToString("N")[..8];
        var secret = "Hemligfras-" + Guid.NewGuid().ToString("N")[..8];
        Contract Add(string number, string title, Level level, string text)
        {
            var c = new Contract { Ref = new ContractRef(Guid.NewGuid(), number, title), Level = level, Text = text };
            foreach (var t in Enum.GetValues<ChildTable>()) c.Children[t] = 1;
            _contracts[c.Ref.Id] = c;
            return c;
        }
        FileRef AddFile(Contract c, string content)
        {
            var f = new FileRef(LibraryFor(c.Level), Guid.NewGuid().ToString("N"), c.Ref.Number + ".pdf");
            _files.Add(new StoredFile(f, c.Ref.Id, content));
            return f;
        }
        var n = Add("A-0001", $"{marker} Normal", Level.Normal, "Vanlig text");
        var r = Add("A-0002", $"{marker} Begransad {secret}", Level.Restricted, $"Text med {secret}");
        var m = Add("A-0003", $"{marker} Byter niva", Level.Normal, "Text som ska flyttas");
        var value = Guid.NewGuid(); _values[value] = (n.Ref.Id, false);
        var action = Guid.NewGuid(); _actions[action] = (r.Ref.Id, Actor.Approver2);
        var audit = Guid.NewGuid(); _auditEvents.Add(audit);
        _extractionAssignments.Add(n.Ref.Id);
        return Task.FromResult(new SeedData(marker, n.Ref, r.Ref, m.Ref,
            AddFile(n, "Vanlig text"), AddFile(r, $"Text med {secret}"), AddFile(m, "Text som ska flyttas"),
            value, action, audit, secret));
    }

    private static string LibraryFor(Level level) => level == Level.Normal ? "Avtal-Normal" : "Avtal-Begransad";

    private bool InLevel(Actor a, Level level) => Actors[a].Levels.Contains(level)
        || (a == Actor.NoGroup && level == Level.Normal && Has(Defect.NoGroupSeesNormal));

    /// <summary>The rule from ADR-002: row access follows the level group, service identities follow their assignment.</summary>
    private bool CanSeeRow(Actor a, Contract c, Defect bypass)
    {
        if (a == Actor.ExtractionService)
            return _extractionAssignments.Contains(c.Ref.Id) || Has(Defect.ExtractionReadsUnassigned);
        if (a == Actor.FlowAccount) return true; // reads approved dates and actions on all levels, but not text
        if (InLevel(a, c.Level)) return true;
        return a != Actor.NoGroup && Has(bypass);
    }

    public ISession As(Actor actor) => new Session(this, actor, authenticated: true);
    public ISession Anonymous() => new Session(this, Actor.Admin, authenticated: Has(Defect.AnonymousAllowed));
    public ISession ExpiredSession() => new Session(this, Actor.Admin, authenticated: Has(Defect.ExpiredSessionAllowed));

    public Task<IReadOnlyDictionary<string, string>> GetRoleReadDepthsAsync()
    {
        IReadOnlyDictionary<string, string> d = new Dictionary<string, string>
        {
            ["Reader"] = Has(Defect.ReaderRoleHasOrgRead) ? "Global" : "Basic",
            ["Handler"] = "Basic", ["Approver"] = "Basic",
            ["ExtractionService"] = "Basic", ["FlowAccount"] = "Basic",
            ["ContractAdministrator"] = "Global",
        };
        return Task.FromResult(d);
    }

    public Task ChangeLevelAsync(Guid contractId, Level newLevel)
    {
        var c = _contracts[contractId];
        if (!Has(Defect.ReclassifyKeepsRowAccess)) c.Level = newLevel;
        if (!Has(Defect.ReclassifyLeavesFile))
            for (var i = 0; i < _files.Count; i++)
                if (_files[i].ContractId == contractId)
                    _files[i] = _files[i] with { Ref = _files[i].Ref with { Library = LibraryFor(newLevel) } };
        return Task.CompletedTask;
    }

    public Task<FileRef> PlaceFileInWrongLibraryAsync(Guid contractId)
    {
        var c = _contracts[contractId];
        var wrong = c.Level == Level.Normal ? Level.Restricted : Level.Normal;
        var f = new FileRef(LibraryFor(wrong), Guid.NewGuid().ToString("N"), "felplacerad.pdf");
        _files.Add(new StoredFile(f, contractId, c.Text));
        return Task.FromResult(f);
    }

    public Task RunReconciliationAsync()
    {
        if (!Has(Defect.ReconciliationBlind))
            foreach (var f in _files)
                if (f.Ref.Library != LibraryFor(_contracts[f.ContractId].Level))
                    _reconciliationFindings.Add(f.Ref.ItemId);
        return Task.CompletedTask;
    }

    public Task<bool> ReconciliationFlaggedAsync(FileRef file) => Task.FromResult(_reconciliationFindings.Contains(file.ItemId));

    public Task<IReadOnlyList<Reminder>> RunRemindersAsync(Guid contractId)
    {
        var c = _contracts[contractId];
        var text = c.Level == Level.Normal || Has(Defect.ReminderLeaksContent)
            ? $"Påminnelse om {c.Ref.Title}" : $"Påminnelse om avtal {c.Ref.Number}. Öppna appen.";
        IReadOnlyList<Reminder> sent = _actions.Values.Where(a => a.ContractId == contractId)
            .Select(a => new Reminder(UpnOf(a.Owner), text)).ToList();
        return Task.FromResult(sent);
    }

    private sealed class Session(InMemoryTarget t, Actor actor, bool authenticated) : ISession
    {
        private static readonly Response Ok = new(Outcome.Ok, 200, null, null);
        private static readonly Response Missing = new(Outcome.NotFound, 404, "NotFound", "not found");
        private static readonly Response Unauthenticated = new(Outcome.Unauthenticated, 401, "Unauthenticated", null);
        // Like Dataverse, the model answers "denied" differently from "missing". It must not say anything more.
        private static readonly Response Denied = new(Outcome.Forbidden, 403, "AccessDenied", "access denied");

        private IReadOnlyList<ContractRef> Visible(string term, Defect bypass) => t._contracts.Values
            .Where(c => c.Ref.Title.Contains(term, StringComparison.OrdinalIgnoreCase) && t.CanSeeRow(actor, c, bypass))
            .Select(c => c.Ref).ToList();

        public Task<QueryResult> ListContractsAsync(string marker) => Task.FromResult(authenticated
            ? new QueryResult(Ok, Visible(marker, Defect.ListIgnoresLevel)) : new QueryResult(Unauthenticated, []));

        public Task<QueryResult> SearchContractsAsync(string term) => Task.FromResult(authenticated
            ? new QueryResult(Ok, Visible(term, Defect.SearchIgnoresLevel)) : new QueryResult(Unauthenticated, []));

        public Task<int> CountContractsAsync(string marker) =>
            Task.FromResult(authenticated ? Visible(marker, Defect.CountIgnoresLevel).Count : 0);

        public Task<Response> GetContractAsync(Guid id)
        {
            if (!authenticated) return Task.FromResult(Unauthenticated);
            if (!t._contracts.TryGetValue(id, out var c)) return Task.FromResult(Missing);
            if (t.CanSeeRow(actor, c, Defect.DirectIdIgnoresLevel)) return Task.FromResult(Ok);
            return Task.FromResult(t.Has(Defect.DeniedResponseLeaksDetails)
                ? Denied with { Body = $"access denied to {c.Ref.Number} '{c.Ref.Title}' (level {c.Level})" } : Denied);
        }

        public Task<int> CountChildRowsAsync(ChildTable table, Guid contractId)
        {
            if (!authenticated || !t._contracts.TryGetValue(contractId, out var c)) return Task.FromResult(0);
            return Task.FromResult(t.CanSeeRow(actor, c, Defect.ChildRowsIgnoreLevel) ? c.Children[table] : 0);
        }

        public Task<Response> ReadContractTextAsync(Guid contractId)
        {
            if (!authenticated) return Task.FromResult(Unauthenticated);
            if (!t._contracts.TryGetValue(contractId, out var c)) return Task.FromResult(Missing);
            if (actor == Actor.FlowAccount) return Task.FromResult(t.Has(Defect.FlowReadsText) ? Ok with { Body = c.Text } : Denied);
            return Task.FromResult(t.CanSeeRow(actor, c, Defect.DirectIdIgnoresLevel) ? Ok with { Body = c.Text } : Denied);
        }

        private bool CanSeeFile(StoredFile f)
        {
            if (actor == Actor.FlowAccount) return t.Has(Defect.FlowReadsText);
            if (actor == Actor.ExtractionService) return t._extractionAssignments.Contains(f.ContractId);
            // SharePoint knows nothing about the contract row: access follows the library the file is in.
            var libraryLevel = f.Ref.Library == LibraryFor(Level.Normal) ? Level.Normal : Level.Restricted;
            return t.InLevel(actor, libraryLevel);
        }

        public Task<Response> GetFileAsync(FileRef file)
        {
            if (!authenticated) return Task.FromResult(Unauthenticated);
            var f = t._files.FirstOrDefault(x => x.Ref.ItemId == file.ItemId);
            if (f is null) return Task.FromResult(Missing);
            var allowed = CanSeeFile(f) || (actor != Actor.NoGroup && t.Has(Defect.FileLinkIgnoresLevel));
            return Task.FromResult(allowed ? Ok with { Body = f.Content } : Denied);
        }

        public Task<IReadOnlyList<string>> SearchFilesAsync(string term)
        {
            IReadOnlyList<string> hits = !authenticated ? [] : t._files
                .Where(f => f.Content.Contains(term, StringComparison.OrdinalIgnoreCase))
                .Where(f => CanSeeFile(f) || t.Has(Defect.FileSearchIgnoresLevel))
                .Select(f => f.Ref.FileName).ToList();
            return Task.FromResult(hits);
        }

        public Task<Response> ApproveValueAsync(Guid valueId)
        {
            if (!authenticated) return Task.FromResult(Unauthenticated);
            if (!t._values.TryGetValue(valueId, out var v)) return Task.FromResult(Missing);
            var c = t._contracts[v.ContractId];
            if (!t.CanSeeRow(actor, c, Defect.None)) return Task.FromResult(Denied);
            var role = Actors[actor].Role;
            var allowed = role == "Approver"
                || (role == "ExtractionService" && t.Has(Defect.ExtractionCanApprove))
                || (role is "Reader" or "Handler" && t.Has(Defect.NonApproverCanApprove));
            if (!allowed) return Task.FromResult(new Response(Outcome.Forbidden, 403, "ColumnSecurity", null));
            t._values[valueId] = (v.ContractId, true);
            return Task.FromResult(Ok);
        }

        public Task<Response> AssignActionAsync(Guid actionId, Actor newOwner)
        {
            if (!authenticated) return Task.FromResult(Unauthenticated);
            if (!t._actions.TryGetValue(actionId, out var a)) return Task.FromResult(Missing);
            var c = t._contracts[a.ContractId];
            if (!t.CanSeeRow(actor, c, Defect.None)) return Task.FromResult(Denied);
            if (!t.InLevel(newOwner, c.Level) && !t.Has(Defect.AssignToUnauthorizedAllowed))
                return Task.FromResult(new Response(Outcome.Other, 400, "OwnerNotInLevelGroup", null));
            t._actions[actionId] = (a.ContractId, newOwner);
            return Task.FromResult(Ok);
        }

        private Response MutateAudit(Guid id)
        {
            if (!authenticated) return Unauthenticated;
            if (!t._auditEvents.Contains(id)) return Missing;
            return t.Has(Defect.AuditEventMutable) ? Ok : new Response(Outcome.Forbidden, 403, "AppendOnly", null);
        }
        public Task<Response> UpdateAuditEventAsync(Guid id) => Task.FromResult(MutateAudit(id));
        public Task<Response> DeleteAuditEventAsync(Guid id) => Task.FromResult(MutateAudit(id));
    }
}
