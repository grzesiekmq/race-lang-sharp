using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

class RgnPhysicsToRace
{
    static string[] StandardLibTypes = { "Maths", "Vector3" };
    static string[] InstanceTypes = { "Car",
     "Engine",
     "Race",
     "Track" }; // te mają instance

    public static void Generate(string assemblyPath, string csPath, string outputPath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("module RgnPhysics\n");

        var asm = Assembly.LoadFrom(assemblyPath);
        var types = new[] {
            "rgn.Car",
            "rgn.Clutch",
            "rgn.Differential",
            "rgn.Engine",
            "rgn.Gearbox",
            "rgn.Rigid",
            "rgn.Suspension",
            "rgn.Wheel"
        };

        // Wczytaj kod .cs
        var csFiles = Directory.GetFiles(csPath, "*.cs", SearchOption.AllDirectories)
                               .ToDictionary(f => Path.GetFileNameWithoutExtension(f),
                                             f => File.ReadAllText(f));

        foreach (var typeName in types)
        {
            var t = asm.GetType(typeName);
            if (t == null) continue;

            // Deklaracja instance lub struct init
            string typeLower = GenInstanceAndStructInit(sb, t);

            // Metody
            foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (m.IsSpecialName || m.DeclaringType == typeof(object)) continue;

                GenMethod(sb, csFiles, t, typeLower, m);

            }
        }

        File.WriteAllText(outputPath, sb.ToString());
        Console.WriteLine($"Generated {outputPath}");
    }

    private static string GenInstanceAndStructInit(StringBuilder sb, Type t)
    {
        string typeLower = t.Name.ToLower();
        if (InstanceTypes.Contains(t.Name))
        {
            sb.AppendLine($"{typeLower} {typeLower}Instance {{ }}\n");
        }
        else
        {
            sb.AppendLine($"struct {t.Name} {{");
            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                sb.AppendLine($"    {f.Name}: {MapType(f.FieldType)}");
            }
            sb.AppendLine("}\n");

            sb.AppendLine($"let {typeLower}_example = {t.Name} {{");
            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                sb.AppendLine($"    {f.Name}: {GetDefaultValue(f.FieldType)},");
            }
            sb.AppendLine("}\n");
        }

        return typeLower;
    }

    private static void GenMethod(StringBuilder sb, Dictionary<string, string> csFiles, Type t, string typeLower, MethodInfo m)
    {

        var argsList = m.GetParameters()
                        .Select(p => $"{p.Name}: {MapType(p.ParameterType)}")
                        .ToList();

        string selfParam = "";
        if (InstanceTypes.Contains(t.Name))
        {
            selfParam = $"{typeLower}Instance: {t.Name}";
            argsList.Insert(0, selfParam);
        }
        else if (!StandardLibTypes.Contains(t.Name))
        {
            selfParam = $"{t.Name.ToLower()}: {t.Name}";
            argsList.Insert(0, selfParam);
        }

        string args = string.Join(", ", argsList);
        sb.AppendLine($"fn {t.Name}.{m.Name}({args}) -> {MapType(m.ReturnType)} {{");

        // Body z C#


        sb.AppendLine(GenBody(csFiles, t, m));
        sb.AppendLine("}\n");

    }

    static string GenBody(Dictionary<string, string> csFiles, Type t, MethodInfo m)
    {
        string body = "// TODO: translated from C#";
        if (csFiles.TryGetValue(t.Name, out var classCode))
        {
            var tree = CSharpSyntaxTree.ParseText(classCode);
            var root = tree.GetCompilationUnitRoot();
            var methodNode = root.DescendantNodes()
                                 .OfType<MethodDeclarationSyntax>()
                                 .FirstOrDefault(md => md.Identifier.Text == m.Name);

            if (methodNode != null && methodNode.Body != null)
            {
                var statements = methodNode.Body.Statements;
                var lines = statements.Select(s => ConvertStatementToRace(s));
                body = string.Join("\n", lines.Select(l => "    " + l));
            }
        }
        return body;

    }

    static string ConvertStatementToRace(StatementSyntax stmt)
    {
        if (stmt is LocalDeclarationStatementSyntax decl)
        {
            var v = decl.Declaration.Variables.First();
            var name = v.Identifier.Text;
            var type = MapType(decl.Declaration.Type.ToString());
            var init = v.Initializer?.Value.ToString() ?? "null";
            return $"let {name}: {type} = {init};";
        }
        else
        {
            // Pozostaw pozostałe statementy tak jak są (np. wywołania funkcji)
            return stmt.ToString();
        }
    }

    static string MapType(Type t)
    {
        if (t == typeof(int)) return "i32";
        if (t == typeof(float)) return "f32";
        if (t == typeof(double)) return "f64";
        if (t.Name == "Vec3") return "vec3";
        if (t.IsArray) return $"[]{MapType(t.GetElementType())}";
        if (t == typeof(void)) return "void";
        return "*void";
    }

    static string MapType(string csType)
    {
        return csType switch
        {
            "float" => "f32",
            "double" => "f64",
            "int" => "i32",
            _ => csType
        };
    }

    static string GetDefaultValue(Type t)
    {
        if (t == typeof(int)) return "0";
        if (t == typeof(float)) return "0.0";
        if (t.Name == "Vec3") return "vec3(0,0,0)";
        if (t.IsArray) return "[]";
        return "null";
    }
}
