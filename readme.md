# RaceLang Compiler (LLVMSharp Backend)

## Overview

This project is a **compiled domain-specific language (DSL)** for **RaceLang**, designed for physics simulation, game logic, and rendering.

Originally, the code generation was implemented in **C**, but the backend has now been rewritten using **LLVMSharp** in C#. This allows RaceLang programs to be **compiled directly to LLVM IR**, enabling:

- Optimized machine code via LLVM.
- Vector types (`vec3`) and structured types.
- Efficient handling of global variables, structs, and functions.
- Strong type safety and easier integration with .NET projects.

---

## Features

- ANTLR-generated parser for RaceLang grammar.
- AST representation of programs.
- LLVMSharp-based compiled code generation (`CodeGenLLVM`).
- Support for:
  - Struct declarations
  - Engine instances
  - Function declarations
  - Member access and expressions
- Basic runtime support for physics and rendering simulation.
- Technical documentation included for reference and extension.

---

## Getting Started

1. Clone the repository:

```bash
git clone https://github.com/grzesiekmq/race-lang.git
cd race-lang
```

2. Build the project using .NET 8:
```
dotnet build
```

3. Run examples:
```
dotnet run --project CompilerDemo
```

4. Modify or extend CodeGenLLVM.cs for your own LLVM IR generation needs.

# Migration Notes (C → LLVMSharp)

- All previous C codegen modules are deprecated.

- LLVMSharp enables direct LLVM IR generation from the AST in C#.

- Structs, global variables, and functions are now managed in C# dictionaries (structTypes and locals) instead of static C structures.

- Type mapping is centralized in MapType() for easy extension.

- Entry points for code generation include GenExpr(), GenEngineInstance(), and GenFnDecl().

- Ensure proper initialization of LLVMBuilder and module before invoking codegen.

# Contributing

To contribute:

1. Create a feature branch (git checkout -b feature/xyz)

2. Implement your changes in C# using LLVMSharp.

3. Add tests for code generation.

4. Submit a pull request.

 

 
# References

LLVMSharp

LLVM Documentation

ANTLR Grammar for RaceLang

## License

This project is open-source under Unlicense





