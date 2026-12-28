using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;

namespace ACE.Server.Entity.AdminUi;

/// <summary>
/// How @adminui sends data to the Daralet Admin Decal plugin. Each reply is JSON in base64, split into system chat lines of
///
///     DAA2|kind|id|index|count|chunk
///
/// The plugin puts the chunks with the same id back together, decodes them and hides these lines from the chat window. The
/// id goes up by one for every reply so chunks from two replies never mix.
///
/// Base64, because other chat plugins act on readable text before the plugin can hide it: Virindi Chat System posts its own
/// copy of any line with coordinates in it ("Hebian-to (39.0S, 83.0E)" in the player list), and that copy showed in chat.
/// DAA1 was the same lines with the JSON as it is.
/// Base64 can read as coordinates by chance too ("2s0W"), so a line ends early rather than hold any (SplitBase64).
/// </summary>
public static partial class AdminUiProtocol
{
    public const string Prefix = "DAA2";

    /// <summary>Short lines, like PlayerUiProtocol's.</summary>
    public const int ChunkSize = 200;

    private static readonly JsonSerializerOptions JsonOptions =
        new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private static int lastReplyId;

    public static List<string> BuildMessages(string kind, object payload)
    {
        return BuildMessages(
            kind,
            JsonSerializer.Serialize(payload, JsonOptions),
            Interlocked.Increment(ref lastReplyId)
        );
    }

    public static List<string> BuildMessages(string kind, string json, int replyId)
    {
        return BuildMessages(Prefix, kind, json, replyId);
    }

    /// <summary>
    /// The encoding and chunking itself, shared with PlayerUiProtocol, which sends the same lines with its own prefix.
    /// </summary>
    internal static List<string> BuildMessages(string prefix, string kind, string json, int replyId, int chunkSize = ChunkSize)
    {
        var base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        var chunks = SplitBase64(base64, chunkSize);
        var messages = new List<string>(chunks.Count);

        for (var i = 0; i < chunks.Count; i++)
        {
            messages.Add($"{prefix}|{kind}|{replyId}|{i + 1}|{chunks.Count}|{chunks[i]}");
        }

        return messages;
    }

    /// <summary>
    /// Splits base64 into chunks of up to chunkSize, ending one early, after the N or S, where it would read as map
    /// coordinates: Virindi Chat System posted its own copy of recipe book lines with "2s0W" and "0N3W" in them. The
    /// plugins only join the chunks, so their lengths don't matter.
    /// </summary>
    internal static List<string> SplitBase64(string base64, int chunkSize)
    {
        var chunks = new List<string>((base64.Length / chunkSize) + 1);
        var start = 0;

        foreach (Match match in CoordinatesRegex().Matches(base64))
        {
            AddChunks(match.Index + match.Length);
        }

        AddChunks(base64.Length);

        if (chunks.Count == 0)
        {
            chunks.Add("");
        }

        return chunks;

        void AddChunks(int end)
        {
            while (start < end)
            {
                var length = Math.Min(chunkSize, end - start);
                chunks.Add(base64.Substring(start, length));
                start += length;
            }
        }
    }

    /// <summary>The first half of anything like "2s0W": a digit and N or S, with digits and E or W after them.</summary>
    [GeneratedRegex("[0-9][NSns](?=[0-9]+[EWew])", RegexOptions.CultureInvariant)]
    private static partial Regex CoordinatesRegex();
}
