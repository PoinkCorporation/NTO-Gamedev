using System;
using System.Collections.Generic;
using System.Text;

public enum DataIssueSeverity
{
    Warning,
    Error
}

public sealed class DataIssue
{
    public DataIssueSeverity Severity { get; }
    public string Source { get; }
    public string Field { get; }
    public string Message { get; }

    public DataIssue(DataIssueSeverity severity, string source, string field, string message)
    {
        Severity = severity;
        Source = source ?? string.Empty;
        Field = field ?? string.Empty;
        Message = message ?? string.Empty;
    }

    public override string ToString() => $"[{Severity}] {Source}.{Field}: {Message}";
}

public sealed class DataValidationReport
{
    readonly List<DataIssue> issues = new List<DataIssue>();

    public IReadOnlyList<DataIssue> Issues => issues;
    public bool HasErrors
    {
        get
        {
            for (int i = 0; i < issues.Count; i++)
                if (issues[i].Severity == DataIssueSeverity.Error) return true;
            return false;
        }
    }

    public void AddWarning(string source, string field, string message) =>
        issues.Add(new DataIssue(DataIssueSeverity.Warning, source, field, message));

    public void AddError(string source, string field, string message) =>
        issues.Add(new DataIssue(DataIssueSeverity.Error, source, field, message));

    public void AddRange(DataValidationReport other)
    {
        if (other?.issues == null) return;
        issues.AddRange(other.issues);
    }

    public string Summary()
    {
        if (issues.Count == 0) return string.Empty;
        var sb = new StringBuilder();
        for (int i = 0; i < issues.Count; i++)
        {
            if (i > 0) sb.AppendLine();
            sb.Append(issues[i]);
        }
        return sb.ToString();
    }
}
