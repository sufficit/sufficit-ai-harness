using System.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sufficit.AI.Harness.Tests;

internal static class CSharpFileLayout
{
    internal const int LineLimit = 400;

    public static string[] Inspect(string path, string source)
    {
        using var reader = new StringReader(source);
        var lines = 0;
        while (reader.ReadLine() is not null) lines++;

        var findings = new List<string>();
        if (lines > LineLimit)
            findings.Add($"{path}: {lines} lines exceed {LineLimit}.");

        var declarations = CSharpSyntaxTree.ParseText(source).GetRoot().DescendantNodes()
            .OfType<TypeDeclarationSyntax>()
            .Where(IsClass)
            .Where(type => !IsPartialContainer(type))
            .ToArray();
        if (declarations.Length > 1)
            findings.Add($"{path}: place each class in its own file ({string.Join(", ", declarations.Select(d => d.Identifier.ValueText))}).");
        return findings.ToArray();
    }

    public static IEnumerable<string> InspectRepository(string workDirectory)
    {
        var root = Git(workDirectory, "rev-parse", "--show-toplevel").TrimEnd('\r', '\n');
        var files = Git(root, "ls-files", "-z", "--cached", "--others", "--exclude-standard", "--", "*.cs");
        foreach (var file in files.Split('\0', StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal))
        {
            var path = Path.Combine(root, file);
            if (!File.Exists(path) || File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) continue;
            foreach (var finding in Inspect(file, File.ReadAllText(path)))
                yield return finding;
        }
    }

    private static bool IsClass(TypeDeclarationSyntax type) =>
        type is ClassDeclarationSyntax ||
        type is RecordDeclarationSyntax record && !record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword);

    private static bool IsPartialContainer(TypeDeclarationSyntax type) =>
        type.Modifiers.Any(SyntaxKind.PartialKeyword) &&
        type.Members is [TypeDeclarationSyntax nested] && IsClass(nested);

    private static string Git(string directory, params string[] arguments)
    {
        var command = new ProcessStartInfo("git") { WorkingDirectory = directory, RedirectStandardOutput = true };
        foreach (var argument in arguments) command.ArgumentList.Add(argument);
        using var process = Process.Start(command) ?? throw new InvalidOperationException("Git did not start.");
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"Git {arguments[0]} failed with exit code {process.ExitCode}.");
        return output;
    }
}
