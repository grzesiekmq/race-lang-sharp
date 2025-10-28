; ModuleID = 'Race'
source_filename = "Race"

@args = private unnamed_addr constant [15 x i8] c"hello racelang\00", align 1

define void @main() {
entry:
  %0 = call i32 @puts(ptr @args)
  ret void
}

declare i32 @puts(ptr)
