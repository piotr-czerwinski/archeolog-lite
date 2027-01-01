using System.Runtime.CompilerServices;

namespace Archeolog.Tests;

/// <summary>
/// If the engine were a separate project, the compiler would guard this border. Here everything is in one project, which is simpler,
/// and a test has to do it.
/// </summary>
public class ArchitectureTests
{
    [Fact]
    public void The_engine_knows_neither_the_screen_nor_Godot()
    {
        var files = Directory.GetFiles(Path.Combine(ProjectDirectory(), "Engine"), "*.cs", SearchOption.AllDirectories);
        Assert.NotEmpty(files);
        Assert.All(files, file =>
        {
            var code = File.ReadAllText(file);
            Assert.DoesNotContain("using Godot", code);
            Assert.DoesNotContain("Archeolog.Desktop", code);
        });
    }

    private static string ProjectDirectory([CallerFilePath] string thisFile = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "../../src/Archeolog"));
}
