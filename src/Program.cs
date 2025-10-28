using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Antlr4.Runtime;
using Antlr4.Runtime.Tree;
using Generated;

using LLVMSharp;
using LLVMSharp.Interop;

class Program
{
    static void PrintTree(IParseTree tree, Parser parser, string indent = "", bool last = true)
    {
        // Wypisz bieżący węzeł
        string nodeText = Trees.GetNodeText(tree, parser);
        Console.Write(indent);
        if (last)
        {
            Console.Write("└──");
            indent += "   ";
        }
        else
        {
            Console.Write("├──");
            indent += "│  ";
        }
        Console.WriteLine(nodeText);

        // Dzieci
        for (int i = 0; i < tree.ChildCount; i++)
        {
            PrintTree(tree.GetChild(i), parser, indent, i == tree.ChildCount - 1);
        }
    }

    static void GccCall(string cFile, string outputFile)
    {
        // Wywołanie GCC
        var gcc = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "gcc",
                Arguments = $"{cFile} -o {outputFile}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            },
        };

        gcc.Start();

        // Asynchronicznie odczytujemy stdout/stderr
        string stdout = gcc.StandardOutput.ReadToEnd();
        string stderr = gcc.StandardError.ReadToEnd();

        // Czekamy aż GCC zakończy
        gcc.WaitForExit();

        if (gcc.ExitCode != 0)
        {
            Console.WriteLine("Compilation failed:");
            Console.WriteLine(stderr);
            return;
        }

        if (!string.IsNullOrEmpty(stdout))
            Console.WriteLine(stdout);

        if (!string.IsNullOrEmpty(stderr))
            Console.WriteLine(stderr);

        Console.WriteLine($"Binary created: {outputFile}");
    }

    static int Main(string[] args)
    {
        var sb = new StringBuilder();
        var inputFile = args[0] ?? "hello.race";
        var input = new AntlrFileStream(inputFile);

        var lexer = new RaceLangLexer(input);

        var tokens = new CommonTokenStream(lexer);

        var parser = new RaceLangParser(tokens);

        var tree = parser.program();

        // var tree = parser.module();

        var visitor = new AstVisitor();


        // LLVM hello racelang
        var context = LLVMContextRef.Create();
        var module = context.CreateModuleWithName("Race");

        var builder = context.CreateBuilder();

        // var fnType = LLVMTypeRef.CreateFunction(LLVMTypeRef.Void, []);

        // var main = module.AddFunction("main", fnType);

        // var entry = main.AppendBasicBlock("entry");

        // builder.PositionAtEnd(entry);

        // var type = LLVMTypeRef.CreateFunction(LLVMTypeRef.Int32, [LLVMTypeRef.CreatePointer(LLVMTypeRef.Int8, 0)], true);

        // var printf = module.AddFunction("printf", type);

        // var msg = builder.BuildGlobalStringPtr("Hello LLVM\n", "msg");

        // builder.BuildCall2(type, printf, [msg]);

        // builder.BuildRetVoid();



        // codegen is codegen C or llvm

        // var codegen = new CodeGenC();

        var codegen = new CodeGenLLVM();

        // Console.WriteLine(tree.ToStringTree());

        PrintTree(tree, parser);

        /*
        tokens.Fill();
        foreach (var t in tokens.GetTokens())
        {
        
            Console.WriteLine($"{t.Text} : {t.Type}");
        }
        */
        var program = visitor.Visit(tree) as ProgramNode;



        Console.WriteLine("AST ----------------------------");
        AstPrinter.Print(program);
        Console.WriteLine("AST end -------------------------");






        foreach (var mod in program.Items)
        {
            foreach (var node in mod.Items)
                if (node != null)
                {
                    if (node is StructDeclNode structDecl)
                    {
                        var item = codegen.GenStructDecl(structDecl);


                        // sb.AppendLine(item);
                    }
                    else if (node is EngineInstanceNode engineInstance)
                    {
                        var item = codegen.GenEngineInstance(engineInstance, module, builder);

                        // Console.WriteLine("engine instance " + item);
                        // sb.AppendLine(item);
                    }
                    else if (node is FnDeclNode fnDecl)
                    {
                        Console.WriteLine("generating fndecl");

                        codegen.GenFnDecl(fnDecl, module, context);



                        // sb.AppendLine(fnCode);
                    }

                    else
                    {
                        Console.WriteLine("fix codegen");
                    }





                }
                else
                {
                    Console.WriteLine("node is null!");
                }
        }


        string fileName = "out.ll";
        module.PrintToFile(fileName);

        Console.WriteLine(fileName + " generated");







        // string fieldsCode = string.Join("\n", structDecl.Fields.Select(f =>
        // $"{MapType(f.Type)} {f.Name};"
        // ));
        Console.WriteLine("--------------------------------");
        Console.WriteLine("\n" + sb.ToString());
        Console.WriteLine("--------------------------------");

        // hardcoded temporarily for reference
        // to convert to dynamic code
        string code =
            @"
#include <stdio.h>

// ----------- struct declaration ------------
typedef struct {
    int horsepower;
    float torque;
} Engine;

typedef struct {
    int maxSpeed;
    int weight;
    Engine engine;
    char* color;
} Car;

// ----------- instances ---------------------
Engine myEngine = {
    .horsepower = 450,
    .torque = 550.5f
};

Car MySuperCar = {
    .maxSpeed = 320,
    .weight   = 1200,  // w C nie ma ""kg"", więc same liczby
    .engine   = { .horsepower = 450, .torque = 550.5f },
    .color    = ""red""
};

// ----------- functions ---------------------
int main() {
    float result = myEngine.horsepower + myEngine.torque;
    printf(""result = %.2f\n"", result);

    printf(""horsepower = %d\n"", myEngine.horsepower);
    printf(""torque = %.2f\n"", myEngine.torque);

    printf(""Car: %s, maxSpeed=%d, weight=%d\n"",
           MySuperCar.color, MySuperCar.maxSpeed, MySuperCar.weight);

    return 0;
}
";

        // Console.WriteLine(code);

        // var cFile = "test.c";
        // var outputFile = args[2];

        // if (codegen.include)
        // {
        //     File.WriteAllText(cFile, codegen.GenIncludeIO() + sb.ToString());
        // }
        // else
        // {
        //     File.WriteAllText(cFile, sb.ToString());
        // }

        // Sprawdzenie, czy plik C istnieje
        // if (!File.Exists(cFile))
        // {
        //     Console.WriteLine($"File {cFile} not found!");
        //     return;
        // }

        // GccCall(cFile, outputFile);

        return 0;
    }
}
