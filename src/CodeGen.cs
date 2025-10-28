using System;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using Generated;

class CodeGenC
{

    public bool include;
    bool vec3Declared = false;

    public string GenIncludeIO()
    {
        return "#include <stdio.h>\n";
    }

    public string GenStructDecl(StructDeclNode structDecl)
    {
        var sb = new StringBuilder();
        sb.AppendLine("typedef struct{");

        foreach (var f in structDecl.Fields)
        {
            sb.AppendLine(GenFieldDecl(f, sb));
        }
        string structDeclName = structDecl.Name;
        sb.AppendLine($"}} {structDeclName};");
        return sb.ToString();
    }

    string MapType(string raceType) =>
        raceType switch
        {
            "i32" => "int",
            "f32" => "float",
            "string" => "char *",
            "vec3" => "vec3",
            // "Engine" => "Engine",
            "RigidBody" => "RigidBody",
            _ => throw new Exception("unknown type " + raceType)

        };

    string GenVec3()
    {
        return @"typedef struct {
    float x, y, z;
} vec3;" + '\n';
    }
    public string GenFieldDecl(FieldDeclNode fieldDecl, StringBuilder sb)
    {
        if (fieldDecl.Type == "vec3" && !vec3Declared)
        {

            sb.Insert(0, GenVec3());

            vec3Declared = true;

        }
        return $"{MapType(fieldDecl.Type)} {fieldDecl.Name};";
    }

    /* Engine myEngine  = {
    .horsepower = 450,
    .torque = 550.5f
}; */
    public string GenEngineInstance(EngineInstanceNode engineInstance)
    {
        var sb = new StringBuilder();

        static string TitleCase(string s) => char.ToUpper(s[0]) + s.Substring(1);

        string structDeclName = TitleCase(engineInstance.Kind);

        Console.WriteLine("structDeclName " + structDeclName);

        sb.AppendLine($"{structDeclName} {engineInstance?.Name} = {{");
        if (engineInstance.Fields != null)
        {
            int index = 0;
            foreach (var f in engineInstance.Fields)
            {
                if (f != null)
                {
                    // Console.WriteLine($"[DEBUG] Field: {f.Name},");

                    int last = engineInstance.Fields.Count - 1;
                    // with comma
                    if (index < last)
                    {
                        sb.AppendLine(GenFieldValue(f, true));
                    }
                    else
                    {
                        sb.AppendLine(GenFieldValue(f, false));
                    }
                    index++;
                }
            }
        }
        sb.AppendLine("};");
        return sb.ToString();
    }

    string NameValue(string name, string value, bool isComma)
    {
        if (isComma)
        {
            return $".{name} = {value},";
        }
        else
        {
            return $".{name} = {value}";
        }
    }

    public string GenFieldValue(FieldValueNode fieldValue, bool isComma)
    {
        Console.WriteLine("value node name " + fieldValue.Name);

        // number
        if (fieldValue.ValueNode is NumberLiteralExpr num)
        {
            if (num.Value.EndsWith("kg"))
            {
                num.Value = num.Value[..num.Value.IndexOf("kg")];


                if (num.Value.Contains('.'))
                {
                    num.Value += 'f';

                }
                return NameValue(fieldValue.Name, num.Value, isComma);
            }

            else if (num.Value.Contains('.'))
            {
                num.Value += 'f';
                return NameValue(fieldValue.Name, num.Value, isComma);

            }


            return NameValue(fieldValue.Name, num.Value, isComma);

        }
        /*     
        ```race
        pos: vec3(0,0,0),
        vel: vec3(0, 0, 1)
        ```
        ```c
        .pos = {0.0f, 0.0f, 0.0f},
        .vel = {0.0f, 0.0f, 1.0f}
        ```

        */ 

        else if (fieldValue.ValueNode is TypeCtorNode typeCtor && typeCtor.Type == "vec3")
        {
            string args = string.Join(", ", typeCtor.Arguments
         .Select(arg => (arg as NumberLiteralExpr).Value + "f"));

            string lbrace = "{";
            string rbrace = "}";
            string value = $"{lbrace}{args}{rbrace}";

            Console.WriteLine(value);

            return NameValue(fieldValue.Name, value, isComma);
        }
        //  string
        else if (fieldValue.ValueNode is StringLiteralExpr str)
        {
            return NameValue(fieldValue.Name, str.Value, isComma);
        }
        // bool
        else if (fieldValue.ValueNode is BoolLiteralExpr boolLit)
        {
            return NameValue(fieldValue.Name, boolLit.Value.ToString(), isComma);
        }
        else{
            Console.WriteLine("wrong match");
        }

        return "";
    }

    /* void main(){
    }
    */
    public string GenFnDecl(FnDeclNode fnDecl)
    {
        var sb = new StringBuilder();

        sb.AppendLine($"{fnDecl.Type} {fnDecl.Name}(){{");
        foreach (var stmt in fnDecl.Statements)
        {
            if (stmt is VarDeclNode varDecl)
            {
                sb.AppendLine(GenVarDecl(varDecl));
            }
            else if (stmt is ExprStmtNode exprStmt)
            {
                sb.AppendLine(GenExpr(exprStmt.Expression));
            }
        }
        sb.AppendLine("}");

        return sb.ToString();
    }

    public string GenExpr(ExprNode exprNode)
    {
        switch (exprNode)
        {
            case FunctionCallNode fnCall:
                return GenFnCall(fnCall);
            case MemberAccessNode memberAccess:

                return GenMemberAccess(memberAccess);
            case IdentifierExprNode idExpr:
                {
                    return idExpr.Name;
                }


        }
        return "";
    }

    /* char* result = "test"; */
    public string GenVarDecl(VarDeclNode varDecl)
    {
        var sb = new StringBuilder();


        if (varDecl.Initializer is NumberLiteralExpr init)
        {

            var value = init.Value;
            if (value.EndsWith("Nm"))
            {
                value = value[..value.IndexOf("Nm")];

                sb.AppendLine($"{MapType(varDecl.Type)} {varDecl.Name} = {value};");
            }
        }
        else if (varDecl.Initializer is StructInitNode structInit)
        {

            sb.AppendLine($"{MapType(varDecl.Type)} {varDecl.Name} =    {GenStructInit(structInit)}");
        }

        return sb.ToString();
    }

    public string GenFnCall(FunctionCallNode fnCall)
    {
        Console.WriteLine("generating fn call");

        var sb = new StringBuilder();
        if (fnCall.Name == "println")
        {
            Console.WriteLine("detected println");

            string str = "";
            include = true;

            // as reference: printf("torque: %d\n", torque);

            for (int i = 0; i < fnCall.Arguments.Count; i++)
            {
                Console.WriteLine("arg type " + fnCall.Arguments[i]);
            }

            var firstArg = fnCall.Arguments[0];

            ExprNode secondArg = null;

            if (fnCall.Arguments.Count > 1)
            {
                secondArg = fnCall?.Arguments[1];
            }

            // torque: in format specifier
            if (firstArg != null && firstArg is StringLiteralExpr strLit)
            {
                string firstArgValue = strLit.Value.Trim('"');

                Console.WriteLine("1st arg: " + firstArgValue);

                str += $"printf(\"{firstArgValue}";



                if (secondArg is MemberAccessNode ma)
                {
                    string fmt = "%d";

                    if (ma.Target is IdentifierExprNode targetId &&
                     AstVisitor.Instances.TryGetValue(targetId.Name, out var inst) &&
                    inst.Fields != null &&
                     ma.Member is IdentifierExprNode memberId)
                    {
                        var field = inst.Fields.FirstOrDefault(f => f.Name == memberId.Name);
                        Console.WriteLine("field type " + field?.Type);

                        // float or int
                        fmt = field?.Type == "f32" ? "%.2f" : "%d";


                    }

                   else if (ma.Target is IdentifierExprNode tId &&
                         AstVisitor.SymbolTable.TryGetValue(tId.Name, out var varNode) &&
                        varNode is VarDeclNode varDecl &&
                        AstVisitor.StructTable.TryGetValue(varDecl.Type, out var structDecl) &&
                        ma.Member is IdentifierExprNode mId)
                    {

                        var field = structDecl.Fields.FirstOrDefault(f => f.Name == mId.Name);

                        // float or int

                        fmt = field?.Type == "f32" ? "%.2f" : "%d";



                    }
                    else
                    {
                        Console.WriteLine("value not found ");
                    }

                        str += fmt;


                }
                else if (secondArg is IdentifierExprNode id)
                {
                    string fmt = "%d";

                    // float or int
                    fmt = id?.Type == "f32" ? "%.2f" : "%d";




                    str += fmt;
                }

                str += "\\n\"";
            }

            Console.WriteLine("fn name, args count: " + fnCall.Name + " " + fnCall.Arguments.Count);

            if (secondArg == null)
            {
                Console.WriteLine("second arg null");
            }
            Console.WriteLine("second arg: " + secondArg);

            // torque

            str += $", {GenExpr(secondArg)}";

            str += ");";

            return str;
        }
        // string str = $"{fnCall.Name}({fnCall.Arguments});";

        /*         foreach(var arg in fnCall.Arguments){

                str += arg;
                }
                str += ")";
         */
        return $"{fnCall.Name}({string.Join(", ",  fnCall.Arguments
        .Select(arg => (arg as NumberLiteralExpr)?.Value))})";
    }

    

    public string GenMemberAccess(MemberAccessNode memberAccess)
    {
        string targetValue = (memberAccess.Target as IdentifierExprNode).Name;
        return $"{targetValue}.{memberAccess.Member?.Name}";
    }

    /* Rigidbody rb  = {
        .pos = vec3(0,0,0),
        .vel = vec3(0,0,1),
        .mass = 1500
        };
     */
    public string GenStructInit(StructInitNode structInit)
    {
        string str = "{";


        int index = 0;

        foreach (var f in structInit.Fields)
        {

            if (f != null)
            {

                int last = structInit.Fields.Count - 1;

                if (index < last)
                {

                    str += GenFieldValue(f, true);
                }
                else
                {
                    str += GenFieldValue(f, false);

                }
                index++;
            }
        }

        str += "};";

        return str;
    }
}
