using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace PatchVerifier;

/// <summary>
/// Transpilers anchor on calls inside the original method. A transpiler patch class declares each anchor
/// with an attribute named <c>ExpectedCallAttribute(string declaringTypeFullName, string methodName, int count)</c>
/// (any namespace; matched by simple name). This check decodes the target method's IL from the game
/// assembly (System.Reflection.Metadata, nothing is executed) and requires exactly <c>count</c>
/// call/callvirt instructions to that member. A transpiler without any such attribute is an error: its
/// anchor could silently disappear in a game update.
/// </summary>
public static class CallAnchorCheck
{
    private static readonly Dictionary<short, OpCode> OpCodesByValue = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(f => (OpCode)f.GetValue(null)!)
        .ToDictionary(o => o.Value);

    public static void Run(string where, Type patchClass, MethodBase original, Report report)
    {
        var anchors = patchClass.GetCustomAttributesData()
            .Where(a => a.AttributeType.Name == "ExpectedCallAttribute" && a.ConstructorArguments.Count == 3)
            .Select(a => (Type: (string)a.ConstructorArguments[0].Value!, Method: (string)a.ConstructorArguments[1].Value!,
                Count: Convert.ToInt32(a.ConstructorArguments[2].Value)))
            .ToList();
        if (anchors.Count == 0)
        {
            report.Error($"{where}: transpiler class declares no [ExpectedCall(type, method, count)] anchor; it cannot be verified offline");
            return;
        }

        List<(string Type, string Method)> calls;
        try
        {
            calls = CallsIn(original);
        }
        catch (Exception e)
        {
            report.Error($"{where}: could not decode the IL of {original.DeclaringType?.FullName}::{original.Name}: {e.Message}");
            return;
        }
        foreach (var a in anchors)
        {
            int found = calls.Count(c => c.Type == a.Type && c.Method == a.Method);
            if (found == a.Count)
                report.Ok($"{where}: transpiler anchor {a.Type}::{a.Method} called {found}x in {original.DeclaringType?.FullName}::{original.Name}");
            else
                report.Error($"{where}: transpiler anchor {a.Type}::{a.Method} expected {a.Count}x in {original.DeclaringType?.FullName}::{original.Name}, found {found}x");
        }
    }

    /// <summary>All call/callvirt targets in the method body, as (declaring type full name, method name).</summary>
    private static List<(string Type, string Method)> CallsIn(MethodBase original)
    {
        string path = original.Module.Assembly.Location;
        using var pe = new PEReader(File.OpenRead(path));
        var md = pe.GetMetadataReader();
        var handle = (MethodDefinitionHandle)MetadataTokens.EntityHandle(original.MetadataToken);
        var def = md.GetMethodDefinition(handle);
        if (def.RelativeVirtualAddress == 0) throw new InvalidOperationException("method has no body");
        byte[] il = pe.GetMethodBody(def.RelativeVirtualAddress).GetILBytes()!;

        var result = new List<(string, string)>();
        int i = 0;
        while (i < il.Length)
        {
            short value = il[i] == 0xFE ? (short)(0xFE00 | il[i + 1]) : il[i];
            i += il[i] == 0xFE ? 2 : 1;
            if (!OpCodesByValue.TryGetValue(value, out var op)) throw new InvalidOperationException($"unknown opcode 0x{value:x} at IL_{i:x4}");
            int operandSize = OperandSize(op.OperandType, il, i);
            if ((op == OpCodes.Call || op == OpCodes.Callvirt) && operandSize == 4)
            {
                int token = BitConverter.ToInt32(il, i);
                var callee = Describe(md, MetadataTokens.EntityHandle(token));
                if (callee.Method != null) result.Add(callee);
            }
            i += operandSize;
        }
        return result;
    }

    private static int OperandSize(OperandType t, byte[] il, int at) => t switch
    {
        OperandType.InlineNone => 0,
        OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
        OperandType.InlineVar => 2,
        OperandType.InlineI8 or OperandType.InlineR => 8,
        OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(il, at),
        _ => 4,
    };

    private static (string Type, string Method) Describe(MetadataReader md, EntityHandle h)
    {
        switch (h.Kind)
        {
            case HandleKind.MethodDefinition:
            {
                var m = md.GetMethodDefinition((MethodDefinitionHandle)h);
                return (TypeName(md, m.GetDeclaringType()), md.GetString(m.Name));
            }
            case HandleKind.MemberReference:
            {
                var r = md.GetMemberReference((MemberReferenceHandle)h);
                return (TypeName(md, r.Parent), md.GetString(r.Name));
            }
            case HandleKind.MethodSpecification:
                return Describe(md, md.GetMethodSpecification((MethodSpecificationHandle)h).Method);
            default:
                return (null, null);
        }
    }

    private static string TypeName(MetadataReader md, EntityHandle h)
    {
        switch (h.Kind)
        {
            case HandleKind.TypeReference:
            {
                var t = md.GetTypeReference((TypeReferenceHandle)h);
                string ns = md.GetString(t.Namespace);
                return ns.Length > 0 ? ns + "." + md.GetString(t.Name) : md.GetString(t.Name);
            }
            case HandleKind.TypeDefinition:
            {
                var t = md.GetTypeDefinition((TypeDefinitionHandle)h);
                string ns = md.GetString(t.Namespace);
                return ns.Length > 0 ? ns + "." + md.GetString(t.Name) : md.GetString(t.Name);
            }
            case HandleKind.TypeSpecification:
                return "(generic)";
            default:
                return null;
        }
    }
}
