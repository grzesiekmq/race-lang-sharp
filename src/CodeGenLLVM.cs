using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LLVMSharp.Interop;

class CodeGenLLVM
{

    Dictionary<string, LLVMTypeRef> structTypes = new();

            Dictionary<string, LLVMValueRef> locals = new();


    public LLVMTypeRef GenStructDecl(StructDeclNode structDecl)
    {
        var fieldTypes = structDecl.Fields.Select(f => MapType(f.Type)).ToArray();

        var structType = LLVMTypeRef.CreateStruct(fieldTypes, false);

        structTypes[structDecl.Name] = structType;

        return structType;
    }

    LLVMTypeRef GetStructTypeByName(string name){
        if(structTypes.TryGetValue(name, out var type)){
            return type;
        }
        return null;
    }

    LLVMTypeRef MapType(string typeName) => typeName switch
    {
        "i32" => LLVMTypeRef.Int32,
        "f32" => LLVMTypeRef.Float,
        "vec3" => GenVec3(),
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
         ulong.Parse((engineInstance.Fields[0].ValueNode as NumberLiteralExpr).Value)),hpPtr);

        var torquePtr = builder.BuildStructGEP2(engineType, engineGlobal, 1, "torquePtr");

        builder.BuildStore(LLVMValueRef.CreateConstReal(LLVMTypeRef.Float, double.Parse((engineInstance.Fields[1].ValueNode as NumberLiteralExpr).Value)), torquePtr);

        return engineGlobal;
    }

    public LLVMValueRef GenFieldValue(FieldValueNode fieldValue)
    {
        return null;
    }

    public LLVMValueRef GenFnDecl(FnDeclNode fnDecl, LLVMModuleRef module)
    {
        var paramTypes = fnDecl.Params.Select(p => MapType(p.Type.Name)).ToArray();

        var returnType = MapType(fnDecl.Type);

        var fnType = LLVMTypeRef.CreateFunction(returnType, paramTypes);

        var fn = module.AddFunction(fnDecl.Name, fnType);


        return fn;
    }

    public LLVMValueRef GenExpr(ExprNode exprNode, LLVMBuilderRef builder)
    {


        switch(exprNode){
            case NumberLiteralExpr num:
                if(num.Value.Contains('.')){
                    return LLVMValueRef.CreateConstReal(LLVMTypeRef.Float, double.Parse(num.Value));
                }
                return LLVMValueRef.CreateConstInt(LLVMTypeRef.Int32, ulong.Parse(num.Value));
            case IdentifierExprNode id:
                return builder.BuildLoad2()            
        }
    }

    public LLVMValueRef GenVarDecl(VarDeclNode varDecl, LLVMBuilderRef builder)
    {
        var type = MapType(varDecl.Type);

        builder.BuildAlloca()

        locals[varDecl.Name] = 
    }

    public LLVMValueRef GenFnCall(FunctionCallNode fnCall)
    {

    }

    public LLVMValueRef GenMemberAccess(MemberAccessNode memberAccess)
    {

    }

    public LLVMValueRef GenStructInit(StructInitNode structInit)
    {

    }



}