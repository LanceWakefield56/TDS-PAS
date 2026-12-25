using BrightPAS.DocGen;

namespace BrightPAS.DocGen.Tests;

/// <summary>Stops a build that has code without notes or an old data dictionary (the rule for every build, docs/developer-guide.md section 4).</summary>
public class NotesTests
{
    /// <summary>The message lists each missing note with its file and line.</summary>
    [Fact]
    public void Every_class_table_column_long_function_and_screen_has_a_note_and_the_pages_are_up_to_date()
    {
        var problems = Checker.Problems(Program.FindRoot());
        Assert.True(problems.Count == 0, $"{problems.Count} problem(s). Add the notes, then run scripts/generate-docs.sh.\n" + string.Join('\n', problems.Take(50)));
    }
}
