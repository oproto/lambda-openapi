using System.Text.Json.Nodes;
using Oproto.Lambda.OpenApi.Merge.Cdk;

namespace Oproto.Lambda.OpenApi.Merge.Lambda.Tests;

/// <summary>
/// Offline checks for rules Step Functions enforces when the debounce state machine is created
/// (both were deploy-time failures in 1.3.0-beta.1).
/// </summary>
public class StateMachineDefinitionTests
{
    private static JsonObject Definition() =>
        JsonNode.Parse(StateMachineDefinitionLoader.LoadDefinition(
            StateMachineDefinitionLoader.CreateSubstitutions("table", "arn:aws:lambda:us-east-1:123456789012:function:merge", "out", 7)))!.AsObject();

    private static IEnumerable<(string Path, string Value)> Strings(JsonNode? node, string path)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var (key, child) in obj)
                    foreach (var s in Strings(child, $"{path}/{key}")) yield return s;
                break;
            case JsonArray array:
                for (var i = 0; i < array.Count; i++)
                    foreach (var s in Strings(array[i], $"{path}/{i}")) yield return s;
                break;
            case JsonValue value when value.TryGetValue<string>(out var s):
                yield return (path, s);
                break;
        }
    }

    [Fact]
    public void WaitSeconds_IsAJsonataExpressionWithTheConfiguredValue()
    {
        var seconds = Definition()["States"]!["WaitForDebounce"]!["Seconds"]!.GetValue<string>();
        Assert.Equal("{% 7 %}", seconds);
    }

    [Fact]
    public void JsonataStrings_StartAndEndWithTheDelimiters()
    {
        var bad = Strings(Definition(), "")
            .Where(s => s.Value.Contains("{%") || s.Value.Contains("%}"))
            .Where(s => !(s.Value.StartsWith("{%") && s.Value.EndsWith("%}")))
            .ToArray();
        Assert.Empty(bad);
    }

    [Fact]
    public void Catch_UsesErrorOutput()
    {
        var raw = StateMachineDefinitionLoader.LoadRawDefinition();
        Assert.DoesNotMatch(@"\$states\.error(?!Output)", raw);
        Assert.Contains("$states.errorOutput", raw);
    }

    [Fact]
    public void DynamoDbItemFields_AreGuarded_BecauseAnUndefinedResultFailsTheState()
    {
        // JSONata that evaluates to undefined raises States.QueryEvaluationError. The debounce item does not exist on the
        // first event and has no mergeStartTime before the first merge, so every read of an item field needs $exists.
        var unguarded = Strings(Definition(), "")
            .Where(s => s.Value.Contains("$states.result.Item.") && !s.Value.Contains("$exists("))
            .Select(s => s.Path)
            .ToArray();
        Assert.Empty(unguarded);
    }
}
