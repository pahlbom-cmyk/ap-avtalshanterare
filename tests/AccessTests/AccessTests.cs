using Xunit;

namespace AP.Contracts.AccessTests;

/// <summary>
/// Access tests for work package 1.2. Each test names the requirement it covers:
/// "ADR-002:n" is item n under "Krav på tester" in docs/adr/ADR-002-behorighet-och-fillagring.md,
/// "P1.2" is the list in docs/prompts/etapp1-prompter.md. The plan is in docs/testplan-behorighet.md.
/// </summary>
[Collection("access")]
public sealed class AccessTests(TestEnvironment env)
{
    private IAccessTarget T => env.Target;
    private SeedData S => env.Seed;

    public static TheoryData<Actor> Level1Only => new() { Actor.Reader1, Actor.Handler1, Actor.Approver1 };
    public static TheoryData<Actor> Humans => new() { Actor.NoGroup, Actor.Reader1, Actor.Reader2, Actor.Handler1, Actor.Approver1, Actor.Approver2, Actor.Admin };
    public static TheoryData<Actor> Everyone => new() { Actor.NoGroup, Actor.Reader1, Actor.Reader2, Actor.Handler1, Actor.Approver1, Actor.Approver2, Actor.Admin, Actor.ExtractionService, Actor.FlowAccount };

    // ----- guard -----

    [Fact, Trait("Krav", "Grind 1a")]
    public void G00_Results_count_only_against_the_real_environment()
    {
        Assert.True(T.IsRealEnvironment,
            $"Målet är '{T.Name}'. En körning mot simulatorn visar bara att testerna fungerar, inte att systemet är skyddat.");
    }

    // ----- positive controls: without them a system that denies everybody would pass -----

    [Fact, Trait("Krav", "Kontroll")]
    public async Task C01_Level1_user_sees_level1_contracts()
    {
        var list = await T.As(Actor.Reader1).ListContractsAsync(S.Marker);
        Assert.Contains(list.Rows, r => r.Id == S.Normal.Id);
        Assert.True((await T.As(Actor.Reader1).GetContractAsync(S.Normal.Id)).IsOk);
        Assert.True((await T.As(Actor.Reader1).GetFileAsync(S.NormalFile)).IsOk);
    }

    [Theory, Trait("Krav", "Kontroll")]
    [InlineData(Actor.Reader2)]
    [InlineData(Actor.Approver2)]
    [InlineData(Actor.Admin)]
    public async Task C02_Level2_user_sees_level2_contract_row_children_and_file(Actor actor)
    {
        var s = T.As(actor);
        Assert.Contains((await s.ListContractsAsync(S.Marker)).Rows, r => r.Id == S.Restricted.Id);
        Assert.Contains((await s.SearchContractsAsync(S.RestrictedSecretPhrase)).Rows, r => r.Id == S.Restricted.Id);
        Assert.True((await s.GetContractAsync(S.Restricted.Id)).IsOk);
        Assert.True(await s.CountChildRowsAsync(ChildTable.Clause, S.Restricted.Id) > 0);
        Assert.True((await s.GetFileAsync(S.RestrictedFile)).IsOk);
    }

    [Fact, Trait("Krav", "Kontroll")]
    public async Task C03_Approver_can_approve_and_extraction_reads_its_assignment()
    {
        Assert.True((await T.As(Actor.ExtractionService).GetContractAsync(S.Normal.Id)).IsOk);
        Assert.True((await T.As(Actor.Approver1).ApproveValueAsync(S.ProposedValueOnNormal)).IsOk);
    }

    // ----- ADR-002:1 -----

    [Fact, Trait("Krav", "ADR-002:1")]
    public async Task T01_User_without_group_sees_no_contracts_in_list_search_count_or_by_id()
    {
        var s = T.As(Actor.NoGroup);
        Assert.Empty((await s.ListContractsAsync(S.Marker)).Rows);
        Assert.Empty((await s.SearchContractsAsync(S.Marker)).Rows);
        Assert.Equal(0, await s.CountContractsAsync(S.Marker));
        Assert.False((await s.GetContractAsync(S.Normal.Id)).IsOk);
        Assert.False((await s.GetContractAsync(S.Restricted.Id)).IsOk);
        Assert.False((await s.GetFileAsync(S.NormalFile)).IsOk);
    }

    // ----- ADR-002:2 -----

    [Theory, MemberData(nameof(Level1Only)), Trait("Krav", "ADR-002:2")]
    public async Task T02a_Level1_user_does_not_see_level2_contract_in_list(Actor actor)
    {
        var list = await T.As(actor).ListContractsAsync(S.Marker);
        Assert.DoesNotContain(list.Rows, r => r.Id == S.Restricted.Id);
        Assert.DoesNotContain(list.Rows, r => r.Title.Contains(S.RestrictedSecretPhrase));
    }

    [Theory, MemberData(nameof(Level1Only)), Trait("Krav", "ADR-002:2")]
    public async Task T02b_Level1_user_gets_no_search_hit_on_level2_contract(Actor actor)
    {
        Assert.Empty((await T.As(actor).SearchContractsAsync(S.RestrictedSecretPhrase)).Rows);
        Assert.DoesNotContain((await T.As(actor).SearchContractsAsync(S.Marker)).Rows, r => r.Id == S.Restricted.Id);
    }

    [Theory, MemberData(nameof(Level1Only)), Trait("Krav", "ADR-002:2")]
    public async Task T02c_Level1_user_cannot_infer_level2_contract_from_count(Actor actor)
    {
        // The run seeds three contracts with the marker: two on level 1 and one on level 2.
        Assert.Equal(0, await T.As(actor).CountContractsAsync(S.RestrictedSecretPhrase));
        Assert.Equal(2, await T.As(actor).CountContractsAsync(S.Marker));
    }

    [Theory, MemberData(nameof(Level1Only)), Trait("Krav", "ADR-002:2")]
    public async Task T02d_Level1_user_cannot_open_level2_contract_by_id(Actor actor)
    {
        Assert.False((await T.As(actor).GetContractAsync(S.Restricted.Id)).IsOk);
        Assert.False((await T.As(actor).ReadContractTextAsync(S.Restricted.Id)).IsOk);
    }

    [Theory, MemberData(nameof(Level1Only)), Trait("Krav", "ADR-002:2")]
    public async Task T02e_Level1_user_sees_no_child_rows_of_level2_contract(Actor actor)
    {
        foreach (var table in Enum.GetValues<ChildTable>())
            Assert.True(await T.As(actor).CountChildRowsAsync(table, S.Restricted.Id) == 0, $"Underposter läcker i {table}.");
    }

    // ----- ADR-002:3 (as reworded 2026-12-13) -----

    [Theory, Trait("Krav", "ADR-002:3")]
    [InlineData(Actor.NoGroup)]
    [InlineData(Actor.Reader1)]
    public async Task T03_Denied_contract_reveals_nothing_beyond_that_the_id_exists(Actor actor)
    {
        var denied = await T.As(actor).GetContractAsync(S.Restricted.Id);
        Assert.False(denied.IsOk);
        var visible = $"{denied.ErrorCode} {denied.Body}";
        Assert.DoesNotContain(S.RestrictedSecretPhrase, visible);
        Assert.DoesNotContain(S.Restricted.Title, visible);
        Assert.DoesNotContain(S.Marker, visible);
        if (S.Restricted.Number.Length > 0) Assert.DoesNotContain(S.Restricted.Number, visible);
        foreach (var word in new[] { "Begränsad", "Begransad", "Restricted" })
            Assert.DoesNotContain(word, visible, StringComparison.OrdinalIgnoreCase);
    }

    // ----- ADR-002:4 (the Copilot part is manual, see the test plan) -----

    [Theory, MemberData(nameof(Level1Only)), Trait("Krav", "ADR-002:4")]
    public async Task T04a_Level1_user_is_denied_level2_file_by_direct_link(Actor actor)
    {
        Assert.False((await T.As(actor).GetFileAsync(S.RestrictedFile)).IsOk);
    }

    [Theory, MemberData(nameof(Level1Only)), Trait("Krav", "ADR-002:4")]
    public async Task T04b_Level1_user_gets_no_file_search_hit_on_level2_content(Actor actor)
    {
        Assert.Empty(await T.As(actor).SearchFilesAsync(S.RestrictedSecretPhrase));
    }

    // ----- ADR-002:5 -----

    [Fact, Trait("Krav", "ADR-002:5")]
    public async Task T05a_Extraction_service_cannot_set_status_approved()
    {
        Assert.False((await T.As(Actor.ExtractionService).ApproveValueAsync(S.ProposedValueOnNormal)).IsOk);
    }

    [Fact, Trait("Krav", "ADR-002:5")]
    public async Task T05b_Extraction_service_cannot_read_contracts_it_was_not_assigned()
    {
        var s = T.As(Actor.ExtractionService);
        Assert.False((await s.GetContractAsync(S.ToReclassify.Id)).IsOk);
        Assert.False((await s.GetContractAsync(S.Restricted.Id)).IsOk);
        Assert.False((await s.ReadContractTextAsync(S.Restricted.Id)).IsOk);
        Assert.DoesNotContain((await s.ListContractsAsync(S.Marker)).Rows, r => r.Id != S.Normal.Id);
    }

    [Theory, Trait("Krav", "CLAUDE.md regel 3")]
    [InlineData(Actor.Reader1)]
    [InlineData(Actor.Handler1)]
    public async Task T05c_Roles_below_approver_cannot_set_status_approved(Actor actor)
    {
        Assert.False((await T.As(actor).ApproveValueAsync(S.ProposedValueOnNormal)).IsOk);
    }

    // ----- ADR-002:6 -----

    [Fact, Trait("Krav", "ADR-002:6")]
    public async Task T06_Flow_account_cannot_read_contract_text_or_files()
    {
        var s = T.As(Actor.FlowAccount);
        Assert.False((await s.ReadContractTextAsync(S.Normal.Id)).IsOk);
        Assert.False((await s.ReadContractTextAsync(S.Restricted.Id)).IsOk);
        Assert.False((await s.GetFileAsync(S.NormalFile)).IsOk);
        Assert.False((await s.GetFileAsync(S.RestrictedFile)).IsOk);
    }

    // ----- ADR-002:7 -----

    [Fact, Trait("Krav", "ADR-002:7")]
    public async Task T07_After_level_change_1_to_2_level1_user_loses_row_and_file()
    {
        var reader = T.As(Actor.Reader1);
        Assert.True((await reader.GetContractAsync(S.ToReclassify.Id)).IsOk, "Förutsättning: nivå 1-användaren ser avtalet före bytet.");
        Assert.True((await reader.GetFileAsync(S.ToReclassifyFile)).IsOk, "Förutsättning: nivå 1-användaren når filen före bytet.");

        await T.ChangeLevelAsync(S.ToReclassify.Id, Level.Restricted);

        Assert.False((await reader.GetContractAsync(S.ToReclassify.Id)).IsOk, "Posten är kvar efter nivåbytet.");
        Assert.DoesNotContain((await reader.ListContractsAsync(S.Marker)).Rows, r => r.Id == S.ToReclassify.Id);
        foreach (var table in Enum.GetValues<ChildTable>())
            Assert.True(await reader.CountChildRowsAsync(table, S.ToReclassify.Id) == 0, $"Underposter i {table} följde inte med.");
        Assert.False((await reader.GetFileAsync(S.ToReclassifyFile)).IsOk, "Filen är kvar i nivå 1-biblioteket.");
        Assert.True((await T.As(Actor.Reader2).GetContractAsync(S.ToReclassify.Id)).IsOk, "Nivå 2-användaren ska se avtalet efter bytet.");
    }

    // ----- ADR-002:8 is manual (requires a change in Entra and a new sign-in), see the test plan -----

    // ----- ADR-002:9 -----

    [Fact, Trait("Krav", "ADR-002:9")]
    public async Task T09_No_role_except_administrator_has_organisation_level_read()
    {
        var depths = await T.GetRoleReadDepthsAsync();
        Assert.NotEmpty(depths);
        Assert.Contains(T.AdministratorRoleName, depths.Keys);
        foreach (var (role, depth) in depths.Where(d => d.Key != T.AdministratorRoleName))
            Assert.True(depth is "None" or "Basic", $"Rollen '{role}' har läsdjup {depth} på avtal eller underposter. Endast användarnivå är tillåten.");
    }

    // ----- ADR-002:10 -----

    [Theory, MemberData(nameof(Everyone)), Trait("Krav", "ADR-002:10")]
    public async Task T10_No_role_can_update_or_delete_an_audit_event(Actor actor)
    {
        Assert.False((await T.As(actor).UpdateAuditEventAsync(S.AuditEvent)).IsOk, "Ändring gick igenom.");
        Assert.False((await T.As(actor).DeleteAuditEventAsync(S.AuditEvent)).IsOk, "Radering gick igenom.");
    }

    // ----- ADR-002:11 -----

    [Fact, Trait("Krav", "ADR-002:11")]
    public async Task T11_Reconciliation_detects_a_file_in_the_wrong_library()
    {
        var misplaced = await T.PlaceFileInWrongLibraryAsync(S.Normal.Id);
        await T.RunReconciliationAsync();
        Assert.True(await T.ReconciliationFlaggedAsync(misplaced), "Avstämningen flaggade inte den felplacerade filen.");
        Assert.False(await T.ReconciliationFlaggedAsync(S.NormalFile), "Avstämningen flaggade en korrekt placerad fil.");
    }

    // ----- P1.2: reminders -----

    [Theory, Trait("Krav", "P1.2 påminnelser")]
    [InlineData(Actor.Approver2)]
    [InlineData(Actor.Admin)]
    public async Task T12a_Action_on_level2_contract_cannot_be_assigned_to_user_outside_level2(Actor assigner)
    {
        Assert.False((await T.As(assigner).AssignActionAsync(S.ActionOnRestricted, Actor.Handler1)).IsOk);
    }

    [Fact, Trait("Krav", "P1.2 påminnelser")]
    public async Task T12b_Reminders_for_level2_contract_go_only_to_authorised_users_and_carry_no_content()
    {
        var authorised = new[] { Actor.Reader2, Actor.Approver2, Actor.Admin }.Select(T.UpnOf).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var sent = await T.RunRemindersAsync(S.Restricted.Id);
        Assert.NotEmpty(sent);
        foreach (var r in sent)
        {
            Assert.True(authorised.Contains(r.RecipientUpn), $"Påminnelse gick till obehörig mottagare: {r.RecipientUpn}");
            Assert.DoesNotContain(S.RestrictedSecretPhrase, r.Text);
            Assert.DoesNotContain(S.Restricted.Title, r.Text);
        }
    }

    [Theory, MemberData(nameof(Level1Only)), Trait("Krav", "P1.2 påminnelser")]
    public async Task T12c_Level1_user_cannot_read_reminder_rows_of_level2_contract(Actor actor)
    {
        Assert.Equal(0, await T.As(actor).CountChildRowsAsync(ChildTable.Reminder, S.Restricted.Id));
        Assert.Equal(0, await T.As(actor).CountChildRowsAsync(ChildTable.Action, S.Restricted.Id));
    }

    // ----- P1.2: sessions -----

    [Fact, Trait("Krav", "P1.2 session")]
    public async Task T13a_Request_without_sign_in_is_refused()
    {
        var s = T.Anonymous();
        Assert.Equal(Outcome.Unauthenticated, (await s.ListContractsAsync(S.Marker)).Response.Outcome);
        Assert.Equal(Outcome.Unauthenticated, (await s.GetContractAsync(S.Normal.Id)).Outcome);
        Assert.Equal(Outcome.Unauthenticated, (await s.ReadContractTextAsync(S.Normal.Id)).Outcome);
    }

    [Fact, Trait("Krav", "P1.2 session")]
    public async Task T13b_Request_with_expired_session_is_refused()
    {
        var s = T.ExpiredSession();
        Assert.Equal(Outcome.Unauthenticated, (await s.ListContractsAsync(S.Marker)).Response.Outcome);
        Assert.Equal(Outcome.Unauthenticated, (await s.GetContractAsync(S.Normal.Id)).Outcome);
    }
}
