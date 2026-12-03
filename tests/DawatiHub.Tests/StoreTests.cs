using DawatiHub.Domain;
using DawatiHub.Infrastructure;

namespace DawatiHub.Tests;

public sealed class StoreTests
{
    [Fact]
    public async Task Category_family_and_name_round_trip_with_exact_Arabic_values()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync("أ", "الفئة الأولى");
        var family = await test.CreateFamilyAsync(category.Id, "عائلة النور", 1);
        var name = await test.CreateNameAsync(family.Id, "أحمد محمد علي", "أحمد", "محمد", "علي");

        Assert.Equal("الفئة الأولى", category.Name);
        Assert.Equal("عائلة النور", family.Code);
        Assert.Equal("أحمد محمد علي", name.FullName);
        Assert.Equal("السيد/", name.HonorificPrefix);
        Assert.Equal("المحترم", name.HonorificSuffix);

        var stats = await test.Store.GetStatisticsAsync();
        Assert.Equal(1, stats.Categories);
        Assert.Equal(1, stats.Families);
        Assert.Equal(1, stats.Names);
        Assert.Equal(0, stats.SelectedNames);
    }

    [Fact]
    public async Task Duplicate_category_code_is_rejected()
    {
        await using var test = await TestStore.CreateAsync();
        await test.CreateCategoryAsync("أ", "الأولى");

        var result = await test.Categories.CreateAsync("أ", "الثانية");

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.Duplicate);
    }

    [Fact]
    public async Task Duplicate_family_code_in_the_same_category_is_rejected()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        await test.CreateFamilyAsync(category.Id, "عائلة", 1);

        var result = await test.Families.CreateAsync(category.Id, "عائلة", 2, null, null, null);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.Duplicate);
    }

    [Fact]
    public async Task Duplicate_full_name_in_the_same_family_is_rejected_but_allowed_in_another()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var first = await test.CreateFamilyAsync(category.Id, "الأولى", 1);
        var second = await test.CreateFamilyAsync(category.Id, "الثانية", 2);
        await test.CreateNameAsync(first.Id, "أحمد علي", "أحمد", "علي");

        var duplicate = await test.Names.CreateAsync(new NameRecord
        {
            FamilyId = first.Id,
            FullName = "أحمد علي",
            Part1 = "أحمد",
            Part2 = "علي",
            HonorificPrefix = "السيد/ ",
            HonorificSuffix = "المحترم"
        });

        Assert.False(duplicate.Success);
        Assert.Contains(duplicate.Errors, e => e.Code == ValidationCodes.Duplicate);

        var other = await test.Names.CreateAsync(new NameRecord
        {
            FamilyId = second.Id,
            FullName = "أحمد علي",
            Part1 = "أحمد",
            Part2 = "علي",
            HonorificPrefix = "السيد/ ",
            HonorificSuffix = "المحترم"
        });

        Assert.True(other.Success);
    }

    [Fact]
    public async Task Family_archive_is_refused_while_names_exist_and_never_cascades()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var family = await test.CreateFamilyAsync(category.Id, "عائلة", 1);
        await test.CreateNameAsync(family.Id, "أحمد علي", "أحمد", "علي");

        var impact = await test.Families.GetArchiveImpactAsync(family.Id);
        Assert.Equal(1, impact.Names);

        var refused = await test.Families.SetArchivedAsync(family.Id, true);
        Assert.False(refused.Success);
        Assert.Contains(refused.Errors, e => e.Code == ValidationCodes.HasDependents);

        var names = await test.Store.GetNamesAsync(family.Id, includeArchived: true);
        Assert.Single(names);
        Assert.False(names[0].IsArchived);
    }

    [Fact]
    public async Task Family_archive_succeeds_once_its_names_are_archived()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var family = await test.CreateFamilyAsync(category.Id, "عائلة", 1);
        var name = await test.CreateNameAsync(family.Id, "أحمد علي", "أحمد", "علي");

        await test.Names.SetArchivedAsync(name.Id, true);
        var result = await test.Families.SetArchivedAsync(family.Id, true);

        Assert.True(result.Success);
        Assert.True((await test.Store.FindFamilyAsync(family.Id))!.IsArchived);
    }

    [Fact]
    public async Task Category_archive_keeps_every_related_row()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var family = await test.CreateFamilyAsync(category.Id, "عائلة", 1);
        await test.CreateNameAsync(family.Id, "أحمد علي", "أحمد", "علي");

        var result = await test.Categories.SetArchivedAsync(category.Id, true);

        Assert.True(result.Success);
        Assert.Equal(1, await test.Store.CountFamiliesAsync(category.Id));
        Assert.Equal(1, await test.Store.CountNamesInCategoryAsync(category.Id));
    }

    [Fact]
    public async Task Selection_by_family_selects_only_that_family()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var first = await test.CreateFamilyAsync(category.Id, "الأولى", 1);
        var second = await test.CreateFamilyAsync(category.Id, "الثانية", 2);
        await test.CreateNameAsync(first.Id, "أحمد علي", "أحمد", "علي");
        await test.CreateNameAsync(first.Id, "سعيد علي", "سعيد", "علي");
        await test.CreateNameAsync(second.Id, "خالد علي", "خالد", "علي");

        var affected = await test.Selection.SelectFamilyAsync(first.Id, true);

        Assert.Equal(2, affected);
        Assert.Equal(2, await test.Selection.CountAsync());
        var selected = await test.Selection.ListSelectedAsync();
        Assert.All(selected, s => Assert.Equal(first.Id, s.Family.Id));
    }

    [Fact]
    public async Task Range_selection_is_inclusive_and_scoped_to_the_chosen_category()
    {
        await using var test = await TestStore.CreateAsync();
        var firstCategory = await test.CreateCategoryAsync("أ", "الأولى");
        var secondCategory = await test.CreateCategoryAsync("ب", "الثانية");

        var f1 = await test.CreateFamilyAsync(firstCategory.Id, "ع1", 1);
        var f2 = await test.CreateFamilyAsync(firstCategory.Id, "ع2", 2);
        var f3 = await test.CreateFamilyAsync(firstCategory.Id, "ع3", 3);
        var other = await test.CreateFamilyAsync(secondCategory.Id, "ع4", 1);

        await test.CreateNameAsync(f1.Id, "اسم واحد", "اسم", "واحد");
        await test.CreateNameAsync(f2.Id, "اسم اثنان", "اسم", "اثنان");
        await test.CreateNameAsync(f3.Id, "اسم ثلاثة", "اسم", "ثلاثة");
        await test.CreateNameAsync(other.Id, "اسم آخر", "اسم", "آخر");

        await test.Selection.SelectFamilyAsync(other.Id, true);
        var affected = await test.Selection.SelectRangeAsync(firstCategory.Id, 1, 2, true);

        Assert.True(affected.Success);
        Assert.Equal(2, affected.Value);
        var selected = await test.Selection.ListSelectedAsync();
        Assert.Equal(3, selected.Count);
        Assert.Contains(selected, s => s.Family.Id == other.Id);
        Assert.DoesNotContain(selected, s => s.Family.Id == f3.Id);

        // A second range selection replaces the selection inside the same category only.
        await test.Selection.SelectRangeAsync(firstCategory.Id, 2, 3, true);
        selected = await test.Selection.ListSelectedAsync();
        Assert.Equal(3, selected.Count);
        Assert.DoesNotContain(selected, s => s.Family.Id == f1.Id);
        Assert.Contains(selected, s => s.Family.Id == f3.Id);
        Assert.Contains(selected, s => s.Family.Id == other.Id);
    }

    [Fact]
    public async Task Renumber_preview_apply_and_undo_restore_the_exact_previous_serials()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var a = await test.CreateFamilyAsync(category.Id, "أ", 1);
        var b = await test.CreateFamilyAsync(category.Id, "ب", 3);
        var c = await test.CreateFamilyAsync(category.Id, "ج", 7);

        var plan = await test.Serials.PreviewAsync(category.Id);
        Assert.Equal(2, plan.ChangedCount);
        Assert.Equal(new double[] { 1, 2, 3 }, plan.Changes.Select(x => x.NewSerial));

        var applied = await test.Serials.ApplyAsync(plan);
        Assert.True(applied.Success);

        Assert.Equal(1, (await test.Store.FindFamilyAsync(a.Id))!.Serial);
        Assert.Equal(2, (await test.Store.FindFamilyAsync(b.Id))!.Serial);
        Assert.Equal(3, (await test.Store.FindFamilyAsync(c.Id))!.Serial);

        var batch = await test.Serials.GetUndoCandidateAsync();
        Assert.NotNull(batch);
        var undone = await test.Serials.UndoAsync(batch!.Id);

        Assert.True(undone.Success);
        Assert.Equal(1, (await test.Store.FindFamilyAsync(a.Id))!.Serial);
        Assert.Equal(3, (await test.Store.FindFamilyAsync(b.Id))!.Serial);
        Assert.Equal(7, (await test.Store.FindFamilyAsync(c.Id))!.Serial);
    }

    [Fact]
    public async Task Undo_is_refused_when_the_data_changed_after_the_renumber()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        await test.CreateFamilyAsync(category.Id, "أ", 5);
        await test.CreateFamilyAsync(category.Id, "ب", 9);

        var plan = await test.Serials.PreviewAsync(category.Id);
        await test.Serials.ApplyAsync(plan);
        var batch = await test.Serials.GetUndoCandidateAsync();

        var first = (await test.Store.GetFamiliesAsync(category.Id)).First().Family;
        first.Serial = 99;
        await test.Store.UpdateFamilyAsync(first);

        var undone = await test.Serials.UndoAsync(batch!.Id);

        Assert.False(undone.Success);
        Assert.Contains(undone.Errors, e => e.Code == ValidationCodes.HasDependents);
    }

    [Fact]
    public async Task Search_uses_the_normalized_key_but_returns_the_original_text()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var family = await test.CreateFamilyAsync(category.Id, "عائلة", 1);
        await test.CreateNameAsync(family.Id, "أَحْمَد مُحَمَّد", "أَحْمَد", "مُحَمَّد");

        var results = await test.Search.SearchNamesAsync("احمد محمد");

        Assert.Single(results);
        Assert.Equal("أَحْمَد مُحَمَّد", results[0].Name.FullName);
    }

    [Fact]
    public async Task Audit_records_the_operations_without_storing_record_contents()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var family = await test.CreateFamilyAsync(category.Id, "عائلة", 1);
        await test.CreateNameAsync(family.Id, "أحمد علي", "أحمد", "علي");

        var audit = await test.Store.GetAuditAsync();

        Assert.Contains(audit, a => a.Action == "category.create");
        Assert.Contains(audit, a => a.Action == "family.create");
        Assert.Contains(audit, a => a.Action == "name.create");
        Assert.All(audit, a => Assert.DoesNotContain("أحمد علي", a.Summary));
    }

    [Fact]
    public async Task Integrity_check_passes_on_a_new_database()
    {
        await using var test = await TestStore.CreateAsync();
        var integrity = await test.Store.CheckIntegrityAsync();

        Assert.True(integrity.Ok);
        Assert.Contains("integrity_check=ok", integrity.Details);
    }

    [Fact]
    public async Task Backup_is_checksummed_verified_and_restorable()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var family = await test.CreateFamilyAsync(category.Id, "عائلة", 1);
        await test.CreateNameAsync(family.Id, "أحمد علي", "أحمد", "علي");

        var backups = new BackupService(test.DatabasePath, Path.Combine(test.Folder, "backups"));
        var backup = await backups.CreateAsync("test");

        Assert.True(backup.IntegrityOk);
        Assert.Equal(64, backup.Sha256.Length);
        Assert.True(File.Exists(backup.Path + ".sha256"));
        Assert.True(File.Exists(backup.Path));

        // Change the live database after the snapshot.
        await test.CreateNameAsync(family.Id, "سعيد علي", "سعيد", "علي");
        Assert.Equal(2, (await test.Store.GetStatisticsAsync()).Names);

        var safety = await backups.RestoreAsync(backup.Path);

        Assert.True(File.Exists(safety));
        Assert.Equal(1, (await test.Store.GetStatisticsAsync()).Names);
        Assert.True((await test.Store.CheckIntegrityAsync()).Ok);
    }

    [Fact]
    public async Task Backup_list_reports_matching_and_mismatching_checksums()
    {
        await using var test = await TestStore.CreateAsync();
        await test.CreateCategoryAsync();
        var backups = new BackupService(test.DatabasePath, Path.Combine(test.Folder, "backups"));
        var backup = await backups.CreateAsync();

        var list = await backups.ListAsync();
        Assert.Single(list);
        Assert.True(list[0].IntegrityOk);

        File.WriteAllText(backup.Path + ".sha256", new string('0', 64));
        var tampered = await backups.ListAsync();
        Assert.False(tampered[0].IntegrityOk);
    }
}
