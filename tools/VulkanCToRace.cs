using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using System.Collections.Generic;

// VulkanCToRace: parse vk.xml and emit minimal .race bindings for Hello Triangle
// Usage: VulkanCToRace.Generate("vk.xml", "Vulkan.race");

class VulkanCToRace
{
    static readonly string[] WantedCommands =
[
    "vkCreateInstance",
    "vkDestroyInstance",
    "vkEnumeratePhysicalDevices",
    "vkGetPhysicalDeviceProperties",
    "vkCreateDevice",
    "vkDestroyDevice",
    "vkGetDeviceQueue",
    "vkCreateShaderModule",
    "vkDestroyShaderModule",
    "vkCreateRenderPass",
    "vkCreatePipelineLayout",
    "vkCreateGraphicsPipelines",
    "vkCreateFramebuffer",
    "vkAllocateCommandBuffers",
    "vkBeginCommandBuffer",
    "vkEndCommandBuffer",
    "vkCmdBeginRenderPass",
    "vkCmdBindPipeline",
    "vkCmdDraw",
    "vkCmdEndRenderPass",
    "vkQueueSubmit",
    "vkDeviceWaitIdle",
    // jeśli korzystasz z KHR swapchain
    "vkCreateSwapchainKHR",
    "vkDestroySurfaceKHR",
    "vkFreeCommandBuffers"
];



    static readonly Dictionary<string, string> SimpleTypeMap = new()
    {
        ["uint32_t"] = "u32",
        ["int32_t"] = "i32",
        ["uint64_t"] = "u64",
        ["size_t"] = "usize",
        ["float"] = "f32",
        ["double"] = "f64",
        ["void"] = "void",
        ["VkBool32"] = "u32",
        ["char"] = "i8"
    };

    static readonly string[] Handles =
    [
        "VkInstance","VkPhysicalDevice","VkDevice","VkQueue","VkCommandBuffer",
        "VkShaderModule","VkPipeline","VkPipelineLayout","VkRenderPass",
        "VkFramebuffer"
    ];

    public static void Generate()
    {
        var vkXmlPath = "vk.xml";
        var outPath = "Vulkan.race";

        if (!File.Exists(vkXmlPath))
        {
            Console.WriteLine("vk.xml not found: " + vkXmlPath);
            return;
        }

        var doc = XDocument.Load(vkXmlPath);

        // przygotuj słownik z commandami: tylko Vulkan, tylko WantedCommands, brak duplikatów
        var commands = doc.Root.Element("commands").Elements("command")
    .Where(c =>
    {
        var apiAttr = (string)c.Attribute("export") ?? "";
        if (!apiAttr.Split(',').Contains("vulkan")) return false;

        var nameElem = c.Element("proto")?.Element("name");
        if (nameElem == null) return false;

        return WantedCommands.Contains(nameElem.Value); // używaj małych liter z XML
    })
    .GroupBy(c => c.Element("proto").Element("name").Value)
    .ToDictionary(g => g.Key, g => g.First());






        Console.WriteLine(string.Join(", ", commands.Keys));


        var sb = new StringBuilder();
        sb.AppendLine("module Vulkan\n");
        sb.AppendLine("// Generated bindings (subset) from vk.xml — minimal Hello Triangle set\n");

        // typy uchwytów
        foreach (var h in Handles)
            sb.AppendLine($"type {h} = u64;");

        sb.AppendLine();

        string[] WantedEnums =
[
  "VkStructureType",
    "VkResult",
    "VkObjectType",
    "VkPipelineBindPoint",
    "VkSubpassContents",
    // dodaj inne, których faktycznie używasz
];

        foreach (var e in doc.Descendants("enums"))
        {
            var nameAttr = e.Attribute("name")?.Value;
            if (string.IsNullOrEmpty(nameAttr) || !WantedEnums.Contains(nameAttr)){

                continue;
            }


            GenerateEnum(e, sb);
        }


        GenerateStructDecls(doc, sb);

        // generowanie extern fn
        foreach (var kv in commands)
        {
            var name = kv.Key;
            var cmd = kv.Value;




            var proto = cmd.Element("proto");
            var retType = GetElementTextExcept(proto, "name");
            var retRace = MapCTypeToRace(retType, null);

            var paramStrings = cmd.Elements("param").Select(p =>
            {
                var pName = p.Element("name")?.Value?.Trim() ?? "arg";
                var pTypeRaw = GetParamRaceType(p);
                var mapped = MapCTypeToRace(pTypeRaw, null);
                return $"{pName}: {mapped}";
            }).ToArray();

            sb.AppendLine($"extern fn {name}({string.Join(", ", paramStrings)}) -> {retRace};");
        }


        // Hello Triangle pseudocode
        sb.AppendLine();
        sb.AppendLine("fn hello_triangle() -> void {");
        sb.AppendLine("    let app = VkApplicationInfo { pApplicationName: \"Hello\", applicationVersion: 1, pEngineName: \"r2e\", engineVersion: 1, apiVersion: 0x401000 }");
        sb.AppendLine("    let instCreate = VkInstanceCreateInfo { pApplicationInfo: &app, enabledLayerCount: 0, ppEnabledLayerNames: [], enabledExtensionCount: 0, ppEnabledExtensionNames: [] }");
        sb.AppendLine("    var inst: VkInstance = 0");
        sb.AppendLine("    vkCreateInstance(&instCreate, null, &inst)");
        sb.AppendLine("}\n");


        File.WriteAllText(outPath, sb.ToString());
        Console.WriteLine("Wrote " + outPath);
    }

    static void GenerateStructDecls(XDocument doc, StringBuilder sb)
    {
        var allowed = new HashSet<string>
    {
        "VkApplicationInfo",
        "VkInstanceCreateInfo",
        "VkDeviceQueueCreateInfo",
        "VkDeviceCreateInfo",
        "VkCommandBufferBeginInfo",
        "VkRenderPassBeginInfo",
        "VkSubmitInfo"
    };

        var structs = doc.Descendants("type")
            .Where(t => (string)t.Attribute("category") == "struct")
            .Where(t => allowed.Contains((string)t.Attribute("name")));

        foreach (var s in structs)
        {
            var name = (string)s.Attribute("name");
            sb.AppendLine($"struct {name} {{");

            foreach (var member in s.Elements("member"))
            {

                var memberName = member.Element("name")?.Value ?? "unnamed";
                sb.AppendLine($"    {memberName}: {GetMemberRaceType(member)};");
            }

            sb.AppendLine("}\n");
        }
    }

    static void GenerateEnum(XElement e, StringBuilder sb)
    {

        var name = e.Attribute("name")?.Value ?? "UnnamedEnum";
        var alias = e.Attribute("alias")?.Value;
        var type = e.Attribute("type")?.Value ?? "";

        // Alias (np. <enums name="VkColorComponentFlags" alias="VkColorComponentFlagBits"/>)
        if (alias != null)
        {
            sb.AppendLine($"type {name} = {alias};");

        }

        sb.AppendLine($"enum {name} {{");

        foreach (var value in e.Elements("enum"))
        {
            var valueName = value.Attribute("name")?.Value;
            var val = value.Attribute("value")?.Value;
            var bitpos = value.Attribute("bitpos")?.Value;
            var aliasVal = value.Attribute("alias")?.Value;

            if (aliasVal != null)
            {
                sb.AppendLine($"    {valueName} = {aliasVal};");
            }
            else if (val != null)
            {
                sb.AppendLine($"    {valueName} = {val};");
            }
            else if (bitpos != null)
            {
                sb.AppendLine($"    {valueName} = 1 << {bitpos};");
            }
            else
            {
                sb.AppendLine($"    {valueName};");
            }
        }

        sb.AppendLine("}");

    }


    static string GetElementTextExcept(XElement el, string exceptChildName)
    {
        // jeśli jest element <type>, zwróć jego zawartość
        var typeElem = el.Element("type");
        if (typeElem != null)
            return typeElem.Value.Trim();

        // w przeciwnym razie zbierz wszystko poza exceptChildName
        var sb = new StringBuilder();
        foreach (var node in el.Nodes())
        {
            if (node is XElement xe && xe.Name.LocalName == exceptChildName)
                continue;
            sb.Append(node.ToString());
        }
        return NormalizeWhitespace(sb.ToString());
    }


    static string NormalizeWhitespace(string s) =>
        string.Join(" ", s.Split(new[] { '\r', '\n', '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries)).Trim();

    static string GetParamRaceType(XElement param)
    {
        string paramName = param.Element("name").Value;
        var typeElem = param.Element("type");
        string baseType = typeElem != null ? typeElem.Value.Trim() : "void";

        // sprawdzamy czy w całym elemencie jest wskaźnik
        bool isPointer = param.Value.Contains('*');


        return MapCTypeToRace(baseType, null, isPointer);
    }

    static string GetMemberRaceType(XElement member)
    {
        if (member == null) return "void";

        // <type> np. "VkDeviceCreateInfo"
        string baseType = member.Element("type")?.Value.Trim() ?? "void";

        // cały tekst <member>, np. "const VkDeviceCreateInfo* pCreateInfo"
        string raw = member.Value.Trim();

        // sprawdź, czy wskaźnik
        bool isPointer = raw.Contains("*");

        // usuń const
        baseType = baseType.Replace("const", "").Trim();

        // mapowanie typów
        string mapped = SimpleTypeMap.TryGetValue(baseType, out var value) ? value : baseType;


        string memberName = member.Element("name")?.Value;

        // char* -> string
        if (isPointer && mapped == "i8")
        {
            // double pointer -> []string
            if (memberName.StartsWith("pp"))
            {
                if (mapped == "void")
                {

                    return "**void";
                }
                return "[]string";
            }
            return "string";
        }

        return isPointer ? $"*{mapped}" : mapped;
    }



    static string MapCTypeToRace(string cTypeRaw, string? paramName, bool forcePointer = false)
    {
        if (string.IsNullOrWhiteSpace(cTypeRaw)) return "*void";

        var s = cTypeRaw.Replace("const", "").Trim();

        bool isPointer = forcePointer || s.EndsWith("*");
        if (isPointer) s = s.TrimEnd('*').Trim();

        string mapped = SimpleTypeMap.TryGetValue(s, out string value) ? value : s;



        if (isPointer && mapped == "i8")
        {
            if (paramName.StartsWith("pp"))
            {
                if (mapped == "void")
                {

                    return "**void";
                }
                return "[]string";
            }

            return "string";
        }

        if (isPointer)
        {

            return $"*{mapped}";
        }

        return mapped;
    }



}
