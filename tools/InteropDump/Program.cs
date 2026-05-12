using System.Text;

if (args.Length < 2)
{
    Console.Error.WriteLine("usage: InteropDump <input.dll> <out.txt> [nsFilter]");
    Console.Error.WriteLine(
        "  nsFilter: namespace prefix (e.g. 'ExposureUnnoticed2'); default = all non-Il2Cpp"
    );
    return 1;
}

var dllPath = args[0];
var outPath = args[1];
var nsFilter = args.Length > 2 ? args[2] : null;

var dllDir = Path.GetDirectoryName(Path.GetFullPath(dllPath));
var rp = new ReaderParameters { AssemblyResolver = new DirectoryAssemblyResolver(dllDir) };

using var module = ModuleDefinition.ReadModule(dllPath, rp);
var sb = new StringBuilder();
int typeCount = 0;

foreach (var t in module.Types)
    typeCount += DumpType(t, sb, nsFilter, false);

File.WriteAllText(outPath, sb.ToString());
Console.WriteLine($"Wrote {typeCount} types to {outPath}");
return 0;

static int DumpType(TypeDefinition t, StringBuilder sb, string nsFilter, bool forceInclude)
{
    int n = 0;
    var ns = t.Namespace ?? "";
    bool include =
        forceInclude
        || (
            nsFilter == null
                ? !ns.StartsWith("Il2Cpp") && !string.IsNullOrEmpty(ns)
                : ns == nsFilter || ns.StartsWith(nsFilter + ".")
        );

    if (include)
    {
        n++;
        var kind =
            t.IsEnum ? "enum"
            : t.IsInterface ? "iface"
            : t.IsValueType ? "struct"
            : "class";
        sb.Append($"## [{kind}] {t.FullName}");
        if (t.BaseType != null && t.BaseType.FullName != "System.Object")
            sb.Append($" : {t.BaseType.FullName}");
        sb.AppendLine();

        if (t.IsEnum)
        {
            foreach (var f in t.Fields)
                if (f.HasConstant)
                    sb.AppendLine($"  = {f.Name} = {f.Constant}");
        }
        else
        {
            foreach (var f in t.Fields)
            {
                if (
                    f.Name.StartsWith("NativeFieldInfoPtr_")
                    || f.Name.StartsWith("NativeMethodInfoPtr_")
                )
                    continue;
                if (f.Name == "isWrapped" || f.Name == "pooledPtr")
                    continue;
                var st = f.IsStatic ? "static " : "";
                sb.AppendLine($"  F {st}{f.Name} : {ShortName(f.FieldType)}");
            }
            foreach (var p in t.Properties)
            {
                var get = p.GetMethod != null ? "get;" : "";
                var set = p.SetMethod != null ? "set;" : "";
                var isStatic = (p.GetMethod?.IsStatic ?? false) || (p.SetMethod?.IsStatic ?? false);
                var st = isStatic ? "static " : "";
                sb.AppendLine($"  P {st}{p.Name} : {ShortName(p.PropertyType)} {{{get}{set}}}");
            }
            foreach (var m in t.Methods)
            {
                if (m.IsGetter || m.IsSetter)
                    continue;
                if (m.Name == ".cctor")
                    continue;
                var ps = string.Join(
                    ", ",
                    m.Parameters.Select(pp => $"{ShortName(pp.ParameterType)} {pp.Name}")
                );
                var st = m.IsStatic ? "static " : "";
                sb.AppendLine($"  M {st}{m.Name}({ps}) : {ShortName(m.ReturnType)}");
            }
        }
        sb.AppendLine();
    }

    foreach (var nt in t.NestedTypes)
        n += DumpType(nt, sb, nsFilter, include);

    return n;
}

static string ShortName(TypeReference tr)
{
    if (tr == null)
        return "?";
    var n = tr.Name;
    // strip generic arity marker `1
    var tick = n.IndexOf('`');
    if (tick >= 0)
        n = n.Substring(0, tick);
    if (tr is GenericInstanceType git)
    {
        var args = string.Join(",", git.GenericArguments.Select(ShortName));
        return $"{n}<{args}>";
    }
    return n;
}

sealed class DirectoryAssemblyResolver : BaseAssemblyResolver
{
    private readonly string _dir;

    public DirectoryAssemblyResolver(string dir)
    {
        _dir = dir;
        AddSearchDirectory(dir);
    }

    public override AssemblyDefinition Resolve(AssemblyNameReference name)
    {
        try
        {
            return base.Resolve(name);
        }
        catch
        { /* missing deps don't matter for dump */
            return null;
        }
    }
}
