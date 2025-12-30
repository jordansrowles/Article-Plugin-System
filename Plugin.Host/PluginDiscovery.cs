using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace Plugin.Host;

public sealed record DiscoveredPlugin(
    string Id,
    string Version,
    string? Description,
    string AssemblyPath,
    IReadOnlyList<string> AssemblyReferences);

public static class PluginDiscovery
{
    private const string ManifestAttributeFullName = "Plugin.Abstractions.PluginManifestAttribute";

    public static DiscoveredPlugin? Discover(string assemblyPath)
    {
        using var stream = File.OpenRead(assemblyPath);
        using var pe = new PEReader(stream);

        if (!pe.HasMetadata)
            return null;

        var reader = pe.GetMetadataReader();

        var manifest = TryReadManifest(reader);
        if (manifest is null)
            return null;

        var refs = reader.AssemblyReferences
            .Select(h => reader.GetAssemblyReference(h))
            .Select(r => reader.GetString(r.Name))
            .OrderBy(x => x)
            .ToArray();

        return new DiscoveredPlugin(
            Id: manifest.Value.Id,
            Version: manifest.Value.Version,
            Description: manifest.Value.Description,
            AssemblyPath: assemblyPath,
            AssemblyReferences: refs);
    }

    private static (string Id, string Version, string? Description)? TryReadManifest(MetadataReader reader)
    {
        var assemblyDef = reader.GetAssemblyDefinition();

        foreach (var attrHandle in assemblyDef.GetCustomAttributes())
        {
            var attr = reader.GetCustomAttribute(attrHandle);
            var typeName = GetAttributeTypeFullName(reader, attr);
            if (!string.Equals(typeName, ManifestAttributeFullName, StringComparison.Ordinal))
                continue;

            var decoded = attr.DecodeValue(new SimpleAttributeTypeProvider());

            // ctor: (string id, string version)
            var id = (string)decoded.FixedArguments[0].Value!;
            var version = (string)decoded.FixedArguments[1].Value!;

            string? description = null;
            foreach (var named in decoded.NamedArguments)
            {
                if (named.Name == "Description")
                    description = (string?)named.Value;
            }

            return (id, version, description);
        }

        return null;
    }

    private static string GetAttributeTypeFullName(MetadataReader reader, CustomAttribute attribute)
    {
        EntityHandle container;

        switch (attribute.Constructor.Kind)
        {
            case HandleKind.MemberReference:
                var memberRef = reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor);
                container = memberRef.Parent;
                break;

            case HandleKind.MethodDefinition:
                var methodDef = reader.GetMethodDefinition((MethodDefinitionHandle)attribute.Constructor);
                container = methodDef.GetDeclaringType();
                break;

            default:
                return string.Empty;
        }

        return container.Kind switch
        {
            HandleKind.TypeReference => GetTypeRefFullName(reader, (TypeReferenceHandle)container),
            HandleKind.TypeDefinition => GetTypeDefFullName(reader, (TypeDefinitionHandle)container),
            _ => string.Empty
        };
    }

    private static string GetTypeRefFullName(MetadataReader reader, TypeReferenceHandle handle)
    {
        var tr = reader.GetTypeReference(handle);
        var ns = reader.GetString(tr.Namespace);
        var name = reader.GetString(tr.Name);
        return string.IsNullOrEmpty(ns) ? name : $"{ns}.{name}";
    }

    private static string GetTypeDefFullName(MetadataReader reader, TypeDefinitionHandle handle)
    {
        var td = reader.GetTypeDefinition(handle);
        var ns = reader.GetString(td.Namespace);
        var name = reader.GetString(td.Name);
        return string.IsNullOrEmpty(ns) ? name : $"{ns}.{name}";
    }

    private sealed class SimpleAttributeTypeProvider : ICustomAttributeTypeProvider<Type>
    {
        public Type GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode switch
        {
            PrimitiveTypeCode.Boolean => typeof(bool),
            PrimitiveTypeCode.Byte => typeof(byte),
            PrimitiveTypeCode.Int16 => typeof(short),
            PrimitiveTypeCode.Int32 => typeof(int),
            PrimitiveTypeCode.Int64 => typeof(long),
            PrimitiveTypeCode.String => typeof(string),
            _ => typeof(object)
        };

        public Type GetSystemType() => typeof(Type);
        public Type GetSZArrayType(Type elementType) => elementType.MakeArrayType();

        public Type GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
            => typeof(object);

        public Type GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
            => typeof(object);

        public Type GetTypeFromSerializedName(string name)
            => Type.GetType(name, throwOnError: false) ?? typeof(object);

        public PrimitiveTypeCode GetUnderlyingEnumType(Type type)
            => PrimitiveTypeCode.Int32;

        public bool IsSystemType(Type type)
            => type == typeof(Type);
    }
}
