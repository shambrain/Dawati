using DawatiHub.Domain;

namespace DawatiHub.Tests;

public sealed class DomainTests
{
    [Fact]
    public void NormalizeForSearch_folds_Arabic_variants_without_changing_the_source()
    {
        const string source = "  أَحْمَد  آلِ  مُحَمَّد  ";

        var key = ArabicText.NormalizeForSearch(source);

        Assert.Equal("احمد ال محمد", key);
        Assert.Equal("  أَحْمَد  آلِ  مُحَمَّد  ", source);
    }

    [Fact]
    public void NormalizeForSearch_folds_alef_maqsura_ta_marbuta_and_tatweel()
    {
        Assert.Equal("مصطفي", ArabicText.NormalizeForSearch("مصطفى"));
        Assert.Equal("حمده", ArabicText.NormalizeForSearch("حمدة"));
        Assert.Equal("محمد", ArabicText.NormalizeForSearch("محـــمد"));
        Assert.Equal("يوسف", ArabicText.NormalizeForSearch("يؤسف"));
    }

    [Fact]
    public void NormalizeForSearch_keeps_latin_text_and_mixed_names()
    {
        Assert.Equal("ahmed علي", ArabicText.NormalizeForSearch("  Ahmed   علي "));
    }

    [Fact]
    public void FormatSerial_has_no_trailing_decimal_for_whole_numbers()
    {
        Assert.Equal("12", ArabicText.FormatSerial(12));
        Assert.Equal("12", ArabicText.FormatSerial(12.0));
        Assert.Equal("12.5", ArabicText.FormatSerial(12.5));
    }

    [Fact]
    public void ComposeFullName_matches_the_legacy_rule_exactly()
    {
        // trim each part, join with one space, never trim the result again.
        var composed = NameFormatting.ComposeFullName(" أحمد ", " بن ", "", "  علي ", " ");

        Assert.Equal("أحمد بن  علي ", composed);
    }

    [Fact]
    public void ComposePrintLine_keeps_the_five_literal_spaces_before_the_suffix()
    {
        var line = NameFormatting.ComposePrintLine("السيد/ ", "أحمد علي", "المحترم");

        Assert.Equal("السيد/ أحمد علي     المحترم", line);
    }

    [Fact]
    public void CompareFullName_reports_a_difference_without_changing_either_value()
    {
        var name = new NameRecord
        {
            FullName = "أحمد علي",
            Part1 = "أحمد",
            Part2 = "محمد",
            Part3 = "علي"
        };

        var comparison = NameRules.CompareFullName(name);

        Assert.True(comparison.Differs);
        Assert.Equal("أحمد علي", comparison.Stored);
        Assert.Equal("أحمد محمد علي  ", comparison.Composed);
        Assert.Equal("أحمد علي", name.FullName);
    }

    [Theory]
    [InlineData(0, ValidationCodes.SerialPositive)]
    [InlineData(-1, ValidationCodes.SerialPositive)]
    [InlineData(1.5, ValidationCodes.SerialWholeNumber)]
    [InlineData(double.NaN, ValidationCodes.SerialPositive)]
    public void Family_validation_rejects_invalid_serials(double serial, string expected)
    {
        var errors = Validation.Family("عائلة", serial);

        Assert.Contains(errors, e => e.Code == expected);
    }

    [Fact]
    public void Family_validation_accepts_a_positive_whole_serial()
    {
        Assert.Empty(Validation.Family("عائلة", 7));
    }

    [Fact]
    public void Numbering_diagnostics_reports_interior_gaps()
    {
        var families = new[]
        {
            Family("a", 1),
            Family("b", 3),
            Family("c", 4)
        };

        var diagnostics = NumberingDiagnosticsAnalyzer.Analyze("cat", families);

        Assert.Equal(new double[] { 2 }, diagnostics.MissingNumbers);
        Assert.Equal(0, diagnostics.TrailingGapCount);
        Assert.False(diagnostics.IsClean);
    }

    [Fact]
    public void Numbering_diagnostics_surfaces_duplicates_and_a_trailing_gap_instead_of_hanging()
    {
        var families = new[]
        {
            Family("a", 1),
            Family("b", 2),
            Family("c", 2)
        };

        var diagnostics = NumberingDiagnosticsAnalyzer.Analyze("cat", families);

        Assert.Equal(new double[] { 2 }, diagnostics.DuplicateSerials);
        Assert.Equal(1, diagnostics.TrailingGapCount);
        Assert.False(diagnostics.IsClean);
    }

    [Fact]
    public void Numbering_diagnostics_surfaces_non_positive_and_non_integral_values()
    {
        var families = new[]
        {
            Family("a", 0),
            Family("b", 1.5),
            Family("c", 3)
        };

        var diagnostics = NumberingDiagnosticsAnalyzer.Analyze("cat", families);

        Assert.Equal(new double[] { 0 }, diagnostics.NonPositiveSerials);
        Assert.Equal(new double[] { 1.5 }, diagnostics.NonIntegralSerials);
        Assert.False(diagnostics.IsClean);
    }

    [Fact]
    public void Renumber_plan_assigns_one_to_n_in_current_serial_order()
    {
        var families = new[]
        {
            Family("b", 5),
            Family("a", 2),
            Family("c", 9)
        };

        var plan = SerialNumbering.Plan("cat", families);

        Assert.Equal(new[] { "a", "b", "c" }, plan.Changes.Select(c => c.FamilyId));
        Assert.Equal(new double[] { 1, 2, 3 }, plan.Changes.Select(c => c.NewSerial));
        Assert.Equal(3, plan.ChangedCount);
    }

    private static Family Family(string id, double serial) => new()
    {
        Id = id,
        CategoryId = "cat",
        Code = id,
        Serial = serial
    };

    [Theory]
    [InlineData("السيد/ أحمد محمد", TextDirection.RightToLeft)]
    [InlineData("عائلة الراشد", TextDirection.RightToLeft)]
    [InlineData("Ankit Mukesh Kumar", TextDirection.LeftToRight)]
    [InlineData("Mr.Pradeep", TextDirection.LeftToRight)]
    [InlineData("122", TextDirection.Neutral)]
    [InlineData("2025-03-27", TextDirection.Neutral)]
    [InlineData("", TextDirection.Neutral)]
    [InlineData(null, TextDirection.Neutral)]
    [InlineData("   ", TextDirection.Neutral)]
    [InlineData("(١٢٣)", TextDirection.Neutral)]
    [InlineData("123 أحمد", TextDirection.RightToLeft)]
    [InlineData("Ahmad أحمد", TextDirection.LeftToRight)]
    [InlineData("«أحمد»", TextDirection.RightToLeft)]
    [InlineData("\u0640\u0640", TextDirection.RightToLeft)]
    // Extended cases: Arabic-Indic digits, mixed runs, presentation forms, combining marks,
    // leading whitespace, Hebrew and emoji. The first strong letter still decides.
    [InlineData("١٢٣ أحمد", TextDirection.RightToLeft)]
    [InlineData("أحمد Ahmad", TextDirection.RightToLeft)]
    [InlineData("Ahmad ١٢٣", TextDirection.LeftToRight)]
    [InlineData("\uFEA4", TextDirection.RightToLeft)]
    [InlineData("\u064E", TextDirection.Neutral)]
    [InlineData("\t\n  أحمد", TextDirection.RightToLeft)]
    [InlineData("שלום", TextDirection.RightToLeft)]
    [InlineData("123-456", TextDirection.Neutral)]
    [InlineData("م", TextDirection.RightToLeft)]
    [InlineData("A", TextDirection.LeftToRight)]
    [InlineData("😀 أحمد", TextDirection.RightToLeft)]
    public void DetectDirection_uses_the_first_strong_character_only(string? value, TextDirection expected)
    {
        Assert.Equal(expected, ArabicText.DetectDirection(value));
    }

    [Fact]
    public void DetectDirection_never_alters_the_text_it_inspects()
    {
        const string mixed = "السيد/ Ahmad محمد 123";
        var before = mixed.ToCharArray();

        _ = ArabicText.DetectDirection(mixed);

        Assert.Equal(before, mixed.ToCharArray());
    }
}
