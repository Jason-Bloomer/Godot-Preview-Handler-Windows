using System.Text;
using System.Text.RegularExpressions;

namespace GodotPreviewHandler;

public enum GodotFileKind
{
    Unknown,
    Scene,
    Resource
}

public sealed class GodotDocument
{
    public GodotFileKind Kind { get; set; } = GodotFileKind.Unknown;
    public string FileName { get; set; } = string.Empty;
    public string HeaderResourceType { get; set; } = string.Empty;
    public string ScriptClass { get; set; } = string.Empty;
    public int FormatVersion { get; set; }
    public int LoadSteps { get; set; }
    public string Uid { get; set; } = string.Empty;

    public List<GodotExtResource> ExternalResources { get; } = new();
    public List<GodotSubResource> SubResources { get; } = new();
    public List<GodotNode> AllNodes { get; } = new();
    public List<GodotNode> RootNodes { get; } = new();
    public List<GodotProperty> RootResourceProperties { get; } = new();
    public List<GodotConnection> Connections { get; } = new();
    public List<string> EditablePaths { get; } = new();
    public string RawPreviewText { get; set; } = string.Empty;
    public bool RawTextTruncated { get; set; }

    public Dictionary<string, GodotExtResource> ExtResourceMap { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, GodotSubResource> SubResourceMap { get; } = new(StringComparer.Ordinal);

    public string GodotEngineVersionLabel => FormatVersion switch
    {
        >= 3 => "Godot 4.x (format 3)",
        2 => "Godot 3.x (format 2)",
        1 => "Godot 2.x (format 1)",
        _ => "Unknown Format"
    };

    public int ScriptCount => ExternalResources.Count(r =>
        r.Type.Equals("Script", StringComparison.OrdinalIgnoreCase) ||
        r.Path.EndsWith(".gd", StringComparison.OrdinalIgnoreCase) ||
        r.Path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase));

    public string ResolveReferenceAnnotation(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var extMatch = GodotTextParser.ExtResourceRefRegex.Match(value);
        if (extMatch.Success)
        {
            string id = extMatch.Groups["id"].Value.Trim('"');
            if (ExtResourceMap.TryGetValue(id, out var ext))
                return $"{ext.Path} [{ext.Type}]";
        }

        var subMatch = GodotTextParser.SubResourceRefRegex.Match(value);
        if (subMatch.Success)
        {
            string id = subMatch.Groups["id"].Value.Trim('"');
            if (SubResourceMap.TryGetValue(id, out var sub))
                return $"Sub-Resource: {sub.Type} ({sub.Id})";
        }

        return string.Empty;
    }
}

public sealed class GodotExtResource
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string Uid { get; set; } = string.Empty;
}

public sealed class GodotSubResource
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public List<GodotProperty> Properties { get; } = new();
}

public sealed class GodotNode
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string ParentPath { get; set; } = string.Empty;
    public string FullPath { get; set; } = string.Empty;
    public string InstanceRef { get; set; } = string.Empty;
    public string InstanceScenePath { get; set; } = string.Empty;
    public string AttachedScriptPath { get; set; } = string.Empty;
    public List<string> Groups { get; } = new();
    public bool UniqueNameInOwner { get; set; }
    public List<GodotProperty> Properties { get; } = new();
    public List<GodotNode> Children { get; } = new();

    public string DisplayType
    {
        get
        {
            if (!string.IsNullOrEmpty(Type))
                return Type;
            if (!string.IsNullOrEmpty(InstanceScenePath))
                return $"Instance ({Path.GetFileName(InstanceScenePath)})";
            if (!string.IsNullOrEmpty(InstanceRef))
                return "Instanced Scene";
            return "Node";
        }
    }
}

public sealed class GodotProperty
{
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string ResolvedNote { get; set; } = string.Empty;
}

public sealed class GodotConnection
{
    public string Signal { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public string Flags { get; set; } = string.Empty;
}

public static class GodotTextParser
{
    private const int MaxRawPreviewChars = 120_000;
    private const int MaxPropertyValueChars = 400;

    private static readonly Regex SectionHeaderRegex = new(
        @"^\[(?<tag>[a-zA-Z0-9_]+)(?<attrs>.*)\]\s*$",
        RegexOptions.Compiled);

    private static readonly Regex AttributeRegex = new(
        @"(?<key>[a-zA-Z0-9_]+)\s*=\s*(?<val>""(?:\\.|[^""\\])*""|\[[^\]]*\]|ExtResource\(\s*(?:""[^""]*""|\d+)\s*\)|SubResource\(\s*(?:""[^""]*""|\d+)\s*\)|[^\s\]]+)",
        RegexOptions.Compiled);

    internal static readonly Regex ExtResourceRefRegex = new(
        @"ExtResource\(\s*(?<id>""[^""]+""|\d+)\s*\)",
        RegexOptions.Compiled);

    internal static readonly Regex SubResourceRefRegex = new(
        @"SubResource\(\s*(?<id>""[^""]+""|\d+)\s*\)",
        RegexOptions.Compiled);

    private static readonly Regex QuotedStringRegex = new(
        @"""([^""]+)""",
        RegexOptions.Compiled);

    public static GodotDocument Parse(string content, string fileName = "")
    {
        var doc = new GodotDocument
        {
            FileName = fileName
        };

        if (content.Length > MaxRawPreviewChars)
        {
            doc.RawPreviewText = content[..MaxRawPreviewChars] + "\n\n... [Truncated for fast preview] ...";
            doc.RawTextTruncated = true;
        }
        else
        {
            doc.RawPreviewText = content;
        }

        string currentSection = string.Empty;
        GodotSubResource? currentSubResource = null;
        GodotNode? currentNode = null;
        GodotProperty? currentProperty = null;
        var multilineValue = new StringBuilder();
        int bracketDepth = 0;

        using var reader = new StringReader(content);
        string? rawLine;
        while ((rawLine = reader.ReadLine()) != null)
        {
            string line = rawLine.Trim();

            if (string.IsNullOrEmpty(line) || line.StartsWith(';'))
            {
                if (bracketDepth == 0)
                    FlushProperty(ref currentProperty, multilineValue);
                continue;
            }

            // Inside a multi-line value (arrays, dicts, shader blocks)
            if (bracketDepth > 0 && currentProperty != null)
            {
                if (multilineValue.Length < MaxPropertyValueChars)
                {
                    multilineValue.Append(' ').Append(line);
                }
                bracketDepth += CountBracketDelta(line);
                if (bracketDepth <= 0)
                {
                    bracketDepth = 0;
                    FlushProperty(ref currentProperty, multilineValue);
                }
                continue;
            }

            // Check for section header: [tag attr=val ...]
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                var headerMatch = SectionHeaderRegex.Match(line);
                if (headerMatch.Success)
                {
                    FlushProperty(ref currentProperty, multilineValue);
                    currentSubResource = null;
                    currentNode = null;

                    string tag = headerMatch.Groups["tag"].Value;
                    string attrsRaw = headerMatch.Groups["attrs"].Value;
                    var attrs = ParseAttributes(attrsRaw);
                    currentSection = tag;

                    switch (tag)
                    {
                        case "gd_scene":
                            doc.Kind = GodotFileKind.Scene;
                            ParseHeaderAttributes(doc, attrs);
                            break;

                        case "gd_resource":
                            doc.Kind = GodotFileKind.Resource;
                            ParseHeaderAttributes(doc, attrs);
                            break;

                        case "ext_resource":
                            var ext = new GodotExtResource
                            {
                                Id = Unquote(attrs.GetValueOrDefault("id", "")),
                                Type = Unquote(attrs.GetValueOrDefault("type", "")),
                                Path = Unquote(attrs.GetValueOrDefault("path", "")),
                                Uid = Unquote(attrs.GetValueOrDefault("uid", ""))
                            };
                            doc.ExternalResources.Add(ext);
                            if (!string.IsNullOrEmpty(ext.Id))
                                doc.ExtResourceMap[ext.Id] = ext;
                            break;

                        case "sub_resource":
                            currentSubResource = new GodotSubResource
                            {
                                Id = Unquote(attrs.GetValueOrDefault("id", "")),
                                Type = Unquote(attrs.GetValueOrDefault("type", ""))
                            };
                            doc.SubResources.Add(currentSubResource);
                            if (!string.IsNullOrEmpty(currentSubResource.Id))
                                doc.SubResourceMap[currentSubResource.Id] = currentSubResource;
                            break;

                        case "node":
                            currentNode = new GodotNode
                            {
                                Name = Unquote(attrs.GetValueOrDefault("name", "Unnamed")),
                                Type = Unquote(attrs.GetValueOrDefault("type", "")),
                                ParentPath = Unquote(attrs.GetValueOrDefault("parent", "")),
                                InstanceRef = attrs.GetValueOrDefault("instance", "")
                            };
                            if (attrs.TryGetValue("groups", out var groupsRaw))
                            {
                                foreach (Match gm in QuotedStringRegex.Matches(groupsRaw))
                                    currentNode.Groups.Add(gm.Groups[1].Value);
                            }
                            if (!string.IsNullOrEmpty(currentNode.InstanceRef))
                            {
                                var m = ExtResourceRefRegex.Match(currentNode.InstanceRef);
                                if (m.Success)
                                {
                                    string id = m.Groups["id"].Value.Trim('"');
                                    if (doc.ExtResourceMap.TryGetValue(id, out var instExt))
                                        currentNode.InstanceScenePath = instExt.Path;
                                }
                            }
                            doc.AllNodes.Add(currentNode);
                            break;

                        case "connection":
                            doc.Connections.Add(new GodotConnection
                            {
                                Signal = Unquote(attrs.GetValueOrDefault("signal", "")),
                                From = Unquote(attrs.GetValueOrDefault("from", "")),
                                To = Unquote(attrs.GetValueOrDefault("to", "")),
                                Method = Unquote(attrs.GetValueOrDefault("method", "")),
                                Flags = Unquote(attrs.GetValueOrDefault("flags", ""))
                            });
                            break;

                        case "editable":
                            string editablePath = Unquote(attrs.GetValueOrDefault("path", ""));
                            if (!string.IsNullOrEmpty(editablePath))
                                doc.EditablePaths.Add(editablePath);
                            break;
                    }
                    continue;
                }
            }

            // Parse property assignment: key = value
            int eqIdx = line.IndexOf('=');
            if (eqIdx > 0)
            {
                string propName = line[..eqIdx].Trim();
                string propVal = line[(eqIdx + 1)..].Trim();

                var prop = new GodotProperty
                {
                    Name = propName,
                    Value = propVal
                };

                if (currentSection == "node" && currentNode != null)
                {
                    currentNode.Properties.Add(prop);
                    if (propName == "unique_name_in_owner" && propVal.Equals("true", StringComparison.OrdinalIgnoreCase))
                        currentNode.UniqueNameInOwner = true;
                }
                else if (currentSection == "sub_resource" && currentSubResource != null)
                {
                    currentSubResource.Properties.Add(prop);
                }
                else if (currentSection == "resource")
                {
                    doc.RootResourceProperties.Add(prop);
                }

                bracketDepth = CountBracketDelta(propVal);
                if (bracketDepth > 0)
                {
                    currentProperty = prop;
                    multilineValue.Clear();
                    multilineValue.Append(propVal);
                }
                else
                {
                    bracketDepth = 0;
                    prop.Value = TruncateValue(propVal);
                }
            }
        }

        FlushProperty(ref currentProperty, multilineValue);

        ResolveReferences(doc);
        BuildNodeHierarchy(doc);

        if (doc.Kind == GodotFileKind.Unknown)
        {
            if (fileName.EndsWith(".tscn", StringComparison.OrdinalIgnoreCase) || doc.AllNodes.Count > 0)
                doc.Kind = GodotFileKind.Scene;
            else if (fileName.EndsWith(".tres", StringComparison.OrdinalIgnoreCase) || doc.RootResourceProperties.Count > 0)
                doc.Kind = GodotFileKind.Resource;
        }

        return doc;
    }

    private static void ParseHeaderAttributes(GodotDocument doc, Dictionary<string, string> attrs)
    {
        doc.HeaderResourceType = Unquote(attrs.GetValueOrDefault("type", ""));
        doc.ScriptClass = Unquote(attrs.GetValueOrDefault("script_class", ""));
        doc.Uid = Unquote(attrs.GetValueOrDefault("uid", ""));
        if (int.TryParse(Unquote(attrs.GetValueOrDefault("format", "0")), out int fmt))
            doc.FormatVersion = fmt;
        if (int.TryParse(Unquote(attrs.GetValueOrDefault("load_steps", "0")), out int steps))
            doc.LoadSteps = steps;
    }

    private static Dictionary<string, string> ParseAttributes(string attrsRaw)
    {
        var dict = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match m in AttributeRegex.Matches(attrsRaw))
        {
            dict[m.Groups["key"].Value] = m.Groups["val"].Value;
        }
        return dict;
    }

    private static void FlushProperty(ref GodotProperty? prop, StringBuilder buffer)
    {
        if (prop == null) return;
        prop.Value = TruncateValue(buffer.ToString());
        buffer.Clear();
        prop = null;
    }

    private static string TruncateValue(string val)
    {
        if (val.Length <= MaxPropertyValueChars)
            return val;
        return val[..MaxPropertyValueChars] + " ... [truncated]";
    }

    private static int CountBracketDelta(string text)
    {
        int delta = 0;
        bool inString = false;
        bool escaped = false;

        foreach (char c in text)
        {
            if (escaped)
            {
                escaped = false;
                continue;
            }
            if (c == '\\' && inString)
            {
                escaped = true;
                continue;
            }
            if (c == '"')
            {
                inString = !inString;
                continue;
            }
            if (!inString)
            {
                if (c is '{' or '[' or '(') delta++;
                else if (c is '}' or ']' or ')') delta--;
            }
        }
        return delta;
    }

    private static void ResolveReferences(GodotDocument doc)
    {
        foreach (var node in doc.AllNodes)
        {
            foreach (var prop in node.Properties)
            {
                prop.ResolvedNote = doc.ResolveReferenceAnnotation(prop.Value);
                if (prop.Name == "script")
                {
                    var m = ExtResourceRefRegex.Match(prop.Value);
                    if (m.Success)
                    {
                        string id = m.Groups["id"].Value.Trim('"');
                        if (doc.ExtResourceMap.TryGetValue(id, out var ext))
                            node.AttachedScriptPath = ext.Path;
                    }
                }
            }
        }

        foreach (var sub in doc.SubResources)
        {
            foreach (var prop in sub.Properties)
                prop.ResolvedNote = doc.ResolveReferenceAnnotation(prop.Value);
        }

        foreach (var prop in doc.RootResourceProperties)
            prop.ResolvedNote = doc.ResolveReferenceAnnotation(prop.Value);
    }

    private static void BuildNodeHierarchy(GodotDocument doc)
    {
        var pathMap = new Dictionary<string, GodotNode>(StringComparer.Ordinal);
        GodotNode? sceneRoot = null;

        foreach (var node in doc.AllNodes)
        {
            if (string.IsNullOrEmpty(node.ParentPath))
            {
                node.FullPath = ".";
                sceneRoot = node;
                doc.RootNodes.Add(node);
                pathMap["."] = node;
                pathMap[node.Name] = node;
            }
            else if (node.ParentPath == ".")
            {
                node.FullPath = node.Name;
                if (sceneRoot != null)
                    sceneRoot.Children.Add(node);
                else
                    doc.RootNodes.Add(node);
                pathMap[node.FullPath] = node;
            }
            else
            {
                node.FullPath = $"{node.ParentPath}/{node.Name}";
                if (pathMap.TryGetValue(node.ParentPath, out var parentNode))
                {
                    parentNode.Children.Add(node);
                }
                else if (sceneRoot != null)
                {
                    sceneRoot.Children.Add(node);
                }
                else
                {
                    doc.RootNodes.Add(node);
                }
                pathMap[node.FullPath] = node;
            }
        }
    }

    private static string Unquote(string s)
    {
        if (s.Length >= 2 && s[0] == '"' && s[^1] == '"')
            return s[1..^1].Replace("\\\"", "\"").Replace("\\\\", "\\");
        return s;
    }
}
