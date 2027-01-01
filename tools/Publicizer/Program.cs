// Usage: Publicizer <in.dll> <out.dll>
// Writes a copy of a game library with every member public. It is used only as a compile-time reference and is never shipped.
using Mono.Cecil;

var resolver = new DefaultAssemblyResolver();
resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(args[0]))!);
var module = ModuleDefinition.ReadModule(args[0], new ReaderParameters { AssemblyResolver = resolver });
foreach (var type in module.Types) Open(type);
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[1]))!);
module.Write(args[1]);

static void Open(TypeDefinition type)
{
    if (type.IsNested) type.IsNestedPublic = true; else type.IsPublic = true;
    // The backing field of an event has the event's own name: leave it private, or the name becomes ambiguous.
    var events = type.Events.Select(e => e.Name).ToHashSet();
    foreach (var field in type.Fields) if (!events.Contains(field.Name)) field.IsPublic = true;
    foreach (var method in type.Methods) if (!method.Name.Contains('.') || method.IsConstructor) method.IsPublic = true;
    foreach (var nested in type.NestedTypes) Open(nested);
}
