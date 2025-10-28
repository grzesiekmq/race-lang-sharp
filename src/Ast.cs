using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// --- AST Base Nodes ---
abstract class AstNode { }

abstract class ExprNode : AstNode { }

class ProgramNode : AstNode
{
    public List<ModuleNode> Items { get; set; } = new();
}


class ImportNode : AstNode
{
    public string ModuleName;
}

class ModuleNode : AstNode
{
    public string Name;
    public List<TopLevelNode> Items { get; set; } = new();
}

abstract class TopLevelNode : AstNode{}

// --- Literals ---
class LiteralExpr : ExprNode
{
    public string Value { get; set; }

    public override string ToString() => $"LiteralExpr({Value})";
}

class NumberLiteralExpr : LiteralExpr
{
    public string Value { get; set; }
}

class StringLiteralExpr : LiteralExpr
{
    public string Value { get; set; }
}

class BoolLiteralExpr : LiteralExpr
{
    public string Value { get; set; }
}

class ParenExpr : ExprNode { }

// --- Identifiers ---
class IdentifierExprNode : ExprNode
{
    public string Name { get; set; }
    public string Type { get; set; }
    public string Value { get; set; }

}

class ExternFnNode : TopLevelNode
{
    public string Name { get; set; } = "";
    public List<ParamNode> Parameters { get; } = new();
    public TypeNode ReturnType { get; set; } = null!;
}

class TypeAliasNode : TopLevelNode
{
    public string Name { get; set; } = "";
    public TypeNode AliasedType { get; set; } = null!;
}

class EnumNode : TopLevelNode
{
    public string Name { get; set; } = "";
    public List<EnumMemberNode> Members { get; } = new();
}

class EnumMemberNode : AstNode
{
    public string Name { get; set; } = "";
    public string? Value { get; set; } // może być NUMBER lub null
}


class TypeCtorNode : ExprNode
{
    public string Type { get; set; }
    public List<ExprNode> Arguments { get; } = new();
}


// --- Unary Expressions ---
class UnaryExprNode : ExprNode
{
    public string Op { get; set; }
    public ExprNode Operand { get; set; }
}

// --- Binary Expressions ---
class BinaryExprNode : ExprNode
{
    public ExprNode Left { get; set; }
    public string Op { get; set; }
    public ExprNode Right { get; set; }
}

// --- Postfix Expressions (Member Access / Function Call) ---
class PostfixExprNode : ExprNode
{
    public ExprNode Base { get; set; }
    public List<ExprNode> PostfixOps { get; set; } = new List<ExprNode>();
}

// --- Instances ---
abstract class InstanceNode : TopLevelNode
{
    public string Kind { get; set; }
    public string Name { get; set; }
    public List<FieldValueNode> Fields { get; set; } = new();
}

class CarInstanceNode : InstanceNode { }

class EngineInstanceNode : InstanceNode { }

class TrackInstanceNode : InstanceNode { }

class RaceInstanceNode : InstanceNode { }

class FieldValueNode : AstNode
{
    public string Name { get; set; }
    public string Type { get; set; }
    public ExprNode ValueNode { get; set; }
}

// --- Structs ---
class StructDeclNode : TopLevelNode
{
    public string Name { get; set; }
    public List<FieldDeclNode> Fields { get; set; } = new();

    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"struct {Name}");
        foreach (var f in Fields)
        {
            sb.AppendLine($"  {f.Type} {f.Name};");
        }
        return sb.ToString();
    }
}

class FieldDeclNode : AstNode
{
    public string Name { get; set; }
    public string Type { get; set; }

    public override string ToString()
    {
        return $"{Name} {Type}";
    }
}

class FnDeclNode : TopLevelNode
{
    public string Name { get; set; }
    public List<ParamNode>? Params { get; set; } = new();
    public List<StatementNode>? Statements { get; set; } = new();
    public string? Type { get; set; }
}

// --- Variable Declarations ---
class VarDeclNode : StatementNode
{
    public string Name { get; set; }
    public string Type { get; set; }
    public bool IsMutable { get; set; }
    public ExprNode? Initializer { get; set; }
}

// --- Assignments ---
class AssignmentNode : AstNode
{
    public ExprNode Left { get; set; }
    public string Op { get; set; }
    public ExprNode Right { get; set; }
}

// --- Systems ---
class SystemDeclNode : AstNode
{
    public string Name { get; set; }
    public List<VarDeclNode> Params { get; set; } = new();
    public List<AstNode> Statements { get; set; } = new();
    public bool IsParallel { get; set; }
}

class StatementNode : AstNode { }

class IfNode : StatementNode
{
    public ExprNode Condition { get; set; }
    public BlockNode ThenBlock { get; set; }
    public BlockNode ElseBlock { get; set; }
}

class ForNode : StatementNode
{
    public StatementNode Init { get; set; }
    public ExprNode Condition { get; set; }
    public StatementNode Update { get; set; }
    public BlockNode Body { get; set; }
}

class ForInNode : StatementNode
{
    public string IteratorName { get; set; } // nazwa zmiennej iterującej
    public ExprNode Collection { get; set; } // wyrażenie po którym iterujemy
    public List<StatementNode> Body { get; set; } = new();
}

class ExprStmtNode : StatementNode
{
    public ExprNode Expression { get; set; }
}

class ReturnNode : StatementNode
{
    public ExprNode ValueNode { get; set; }
}

class ArrayExprNode : AstNode
{
    public List<AstNode> Elements { get; set; } = new();
}

class BlockNode : AstNode
{
    public List<AstNode> Statements { get; set; } = new();
}

class ComponentListNode : AstNode
{
    public List<AstNode> Components { get; set; } = new();
}



class ShaderDeclNode : AstNode
{
    public string Name;
    public ShaderTypeNode Type;
}

class ShaderTypeNode : AstNode
{
    public string TypeName;
}

class LValueNode : AstNode
{
    public string Name;
}

class ParamNode : AstNode
{
    public string Name;
    public TypeNode Type;
}

class TypeNode : AstNode
{
    public string Name;
}

class ParamListNode : AstNode
{
    public List<ParamNode> Params { get; set; } = new();
}

class PostfixOpNode : AstNode
{
    public string Text;
}

class StructInitNode : ExprNode
{
    public string TypeName;
    public List<FieldValueNode> Fields { get; set; } = new();
}

class MemberAccessNode : ExprNode
{
    public ExprNode Target { get; set; }
    public IdentifierExprNode Member { get; set; }
}

class FunctionCallNode : ExprNode
{
    public string Name { get; set; }

    public List<AstNode> Arguments { get; set; } = new();

    public override string ToString()
    {
        return Name;
    }
}
