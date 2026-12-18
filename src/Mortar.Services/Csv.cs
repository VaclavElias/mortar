using System.Text;

namespace Mortar.Services;

/// <summary>
/// Writes and reads comma-separated values as a spreadsheet does (RFC 4180): a cell with a comma, a quote or
/// a line break stands in quotes, and a quote in it is doubled.
/// </summary>
internal static class Csv
{
    // A spreadsheet takes a cell that starts with one of these for a formula and runs it.
    private const string FormulaStarts = "=+-@\t\r";

    /// <summary>
    /// Writes the rows, each ending with a line break.
    /// </summary>
    internal static string Write(IEnumerable<IReadOnlyList<string>> rows)
    {
        var text = new StringBuilder();

        foreach (var row in rows)
        {
            text.AppendJoin(',', row.Select(Quote)).Append("\r\n");
        }

        return text.ToString();
    }

    /// <summary>
    /// Reads the rows, without the empty lines. A byte order mark at the start is no part of the first cell.
    /// </summary>
    internal static List<List<string>> Read(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        var isQuoted = false;

        for (var index = text.StartsWith('\uFEFF') ? 1 : 0; index < text.Length; index++)
        {
            var character = text[index];
            var next = index + 1 < text.Length ? text[index + 1] : '\0';

            if (isQuoted)
            {
                if (character != '"')
                {
                    cell.Append(character);
                }
                else if (next == '"')
                {
                    cell.Append('"');
                    index++;
                }
                else
                {
                    isQuoted = false;
                }
            }
            else if (character == '"')
            {
                isQuoted = true;
            }
            else if (character == ',')
            {
                EndCell(row, cell);
            }
            else if (character is '\r' or '\n')
            {
                if (character == '\r' && next == '\n') index++;

                EndCell(row, cell);
                EndRow(rows, ref row);
            }
            else
            {
                cell.Append(character);
            }
        }

        EndCell(row, cell);
        EndRow(rows, ref row);

        return rows;
    }

    private static string Quote(string cell)
    {
        var guarded = IsFormulaLike(cell) ? "'" + cell : cell;

        return guarded.AsSpan().IndexOfAny(",\"\r\n") >= 0 || guarded != guarded.Trim()
            ? "\"" + guarded.Replace("\"", "\"\"") + "\""
            : guarded;
    }

    // Written with an apostrophe before it, which a spreadsheet takes for "this is text", and read without it again.
    // A cell that had apostrophes of its own before such a start gets one more, so it comes back as it was.
    private static bool IsFormulaLike(string cell)
    {
        var start = cell.AsSpan().TrimStart('\'');

        return start.Length > 0 && FormulaStarts.Contains(start[0]);
    }

    private static void EndCell(List<string> row, StringBuilder cell)
    {
        var text = cell.ToString();
        cell.Clear();

        row.Add(text.StartsWith('\'') && IsFormulaLike(text) ? text[1..] : text);
    }

    private static void EndRow(List<List<string>> rows, ref List<string> row)
    {
        if (row.Exists(cell => cell.Length > 0)) rows.Add(row);

        row = [];
    }
}