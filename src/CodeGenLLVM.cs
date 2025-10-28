using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LLVMSharp.Interop;

class CodeGenLLVM
{

    Dictionary<string, LLVMTypeRef> structTypes = new();

    Dictionary<string, LLVMValueRef> locals = new();

    Dictionary<string, LLVMTypeRef> fnReturnTypes = new();

    public LLVMTypeRef GenStructDecl(StructDeclNode structDecl)
    {
        var fieldTypes = structDecl.Fields.Select(f => MapType(f.Type)).ToArray();

        var structType = LLVMTypeRef.CreateStruct(fieldTypes, false);

        structTypes[structDecl.Name] = structType;

        return structType;
    }

    LLVMTypeRef GetStructTypeByName(string name)
    {
        if (structTypes.TryGetValue(name, out var type))
        {
            return type;
        }
        return null;
    }

    LLVMTypeRef MapType(string typeName) => typeName switch
    {
        "i32" => LLVMTypeRef.Int32,
        "f32" => LLVMTypeRef.Float,
        "vec3" => GenVec3(),
        "string" => LLVMTypeRef.CreatePointer(LLVMTypeRef.Int8, 0),
        "void" => LLVMTypeRef.Void,
        _ => throw new Exception("unknown type")
    };



    public LLVMTypeRef GenVec3()
    {
        var floatType = LLVMTypeRef.Float;

        return LLVMTypeRef.CreateStruct([floatType, floatType, floatType], false);
    }



    public LLVMValueRef GenEngineInstance(EngineInstanceNode engineInstance, LLVMModuleRef module, LLVMBuilderRef builder)
    {
        var engineType = GetStructTypeByName("Engine");

        var engineGlobal = module.AddGlobal(engineType, engineInstance.Name);

        engineGlobal.Initializer = LLVMValueRef.CreateConstNull(engineType);

        var hpPtr = builder.BuildStructGEP2(engineType, engineGlobal, 0, "hpPtr");

        builder.BuildStore(LLVMValueRef.CreateConstInt(LLVMTypeRef.Int32,
         ulong.Parse((engineInstance.Fields[0].ValueNode as NumberLiteralExpr).Value)), hpPtr);

        var torquePtr = builder.BuildStructGEP2(engineType, engineGlobal, 1, "torquePtr");

        builder.BuildStore(LLVMValueRef.CreateConstReal(LLVMTypeRef.Float, double.Parse((engineInstance.Fields[1].ValueNode as NumberLiteralExpr).Value)), torquePtr);

        return engineGlobal;
    }

    public LLVMValueRef GenFieldValue(FieldValueNode fieldValue)
    {
        return null;
    }

    public LLVMValueRef GenFnDecl(FnDeclNode fnDecl, LLVMModuleRef module, LLVMContextRef context)
    {
        var paramTypes = fnDecl.Params.Select(p => MapType(p.Type.Name)).ToArray();

        var builder = context.CreateBuilder();


        var returnType = MapType(fnDecl.Type);


        var fnType = LLVMTypeRef.CreateFunction(returnType, paramTypes);

        var fn = module.AddFunction(fnDecl.Name, fnType);

        var entry = fn.AppendBasicBlock("entry");
        builder.PositionAtEnd(entry);

        foreach (var s in fnDecl.Statements)
        {
            if (s is ExprStmtNode exprStmt)
            {
                if (exprStmt.Expression is FunctionCallNode fnCall)
                {
                    GenExpr(fnCall, builder, module);
                }
            }
        }




        builder.BuildRetVoid();


        fnReturnTypes[fnDecl.Name] = returnType;

        return fn;

    }

    public LLVMValueRef GenExpr(ExprNode exprNode, LLVMBuilderRef builder, LLVMModuleRef module)
    {


        switch (exprNode)
        {
            case FunctionCallNode fnCall:
                Console.WriteLine("generating fncall");

                GenFnCall(fnCall, builder, module);
                return null;
            case NumberLiteralExpr num:
                if (num.Value.Contains('.'))
                {
                    return LLVMValueRef.CreateConstReal(LLVMTypeRef.Float, double.Parse(num.Value));
                }
                return LLVMValueRef.CreateConstInt(LLVMTypeRef.Int32, ulong.Parse(num.Value));
            case IdentifierExprNode id:
                return builder.BuildLoad2(MapType(id.Type), locals[id.Value]);

            case StringLiteralExpr str:
                return builder.BuildGlobalStringPtr(str.Value);
        }
        return null;
    }

    public LLVMValueRef GenVarDecl(VarDeclNode varDecl, LLVMBuilderRef builder)
    {
        var type = MapType(varDecl.Type);

        var value = builder.BuildAlloca(type);

        locals[varDecl.Name] = value;
        return value;
    }

    public void GenFnCall(FunctionCallNode fnCall, LLVMBuilderRef builder, LLVMModuleRef module)
    {
        // println("hello racelang")

        var fn = module.GetNamedFunction(fnCall.Name);

        if (fnCall.Name == "println")
        {
            Console.WriteLine("detected println");



            var fnType = LLVMTypeRef.CreateFunction(MapType("i32"), [LLVMTypeRef.CreatePointer(LLVMTypeRef.Int8, 0)],
               false);
            fn = module.AddFunction("puts", fnType);



            var args = builder.BuildGlobalStringPtr(

             ((StringLiteralExpr)fnCall.Arguments[0]).Value.Trim('"')
            , "args"
            );
            builder.BuildCall2(fnType, fn, [args]);


        }


        // normal function e.g test
        else
        {

            builder.BuildCall2(fnReturnTypes[fnCall.Name],
            fn, fnCall.Arguments.Select(arg => GenExpr((ExprNode)arg, builder, module)).ToArray());
        }
    }

    public LLVMValueRef GenMemberAccess(MemberAccessNode memberAccess)
    {
        return null;
    }

    public LLVMValueRef GenStructInit(StructInitNode structInit)
    {
        return null;

    }



}