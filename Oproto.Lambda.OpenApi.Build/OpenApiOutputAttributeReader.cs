using System;
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace Oproto.Lambda.OpenApi.Build;

/// <summary>
///     Reads the specification JSON from the assembly-level <c>OpenApiOutputAttribute</c> straight from the
///     assembly's metadata tables.
/// </summary>
/// <remarks>
///     Nothing is resolved or loaded: the attribute is matched by the namespace and name of its type, and the
///     first constructor argument is decoded from the attribute blob. Other assembly attributes (such as
///     <c>[assembly: LambdaSerializer]</c>) are never touched, so their assemblies do not need to be present
///     next to the target assembly (issue #52).
/// </remarks>
internal static class OpenApiOutputAttributeReader
{
    private const string AttributeNamespace = "Oproto.Lambda.OpenApi.Attributes";
    private const string AttributeName = "OpenApiOutputAttribute";

    /// <summary>
    ///     Returns the JSON, or null when the assembly has no <c>OpenApiOutputAttribute</c>.
    /// </summary>
    public static string Read(string assemblyPath)
    {
        using var stream = File.OpenRead(assemblyPath);
        using var pe = new PEReader(stream);
        if (!pe.HasMetadata) return null;

        var reader = pe.GetMetadataReader();
        foreach (var handle in reader.GetAssemblyDefinition().GetCustomAttributes())
        {
            var attribute = reader.GetCustomAttribute(handle);
            if (!IsOpenApiOutput(reader, attribute.Constructor)) continue;

            var blob = reader.GetBlobReader(attribute.Value);
            // Custom attribute blob: prolog 0x0001, then the fixed arguments. The first one is the JSON string.
            if (blob.Length < 2 || blob.ReadUInt16() != 0x0001) return null;
            return blob.ReadSerializedString();
        }

        return null;
    }

    private static bool IsOpenApiOutput(MetadataReader reader, EntityHandle constructor)
    {
        switch (constructor.Kind)
        {
            case HandleKind.MemberReference:
                {
                    var parent = reader.GetMemberReference((MemberReferenceHandle)constructor).Parent;
                    if (parent.Kind == HandleKind.TypeReference)
                    {
                        var type = reader.GetTypeReference((TypeReferenceHandle)parent);
                        return reader.StringComparer.Equals(type.Name, AttributeName) &&
                               reader.StringComparer.Equals(type.Namespace, AttributeNamespace);
                    }

                    if (parent.Kind == HandleKind.TypeDefinition)
                        return IsOpenApiOutputDefinition(reader, (TypeDefinitionHandle)parent);
                    return false;
                }
            case HandleKind.MethodDefinition:
                {
                    var declaring = reader.GetMethodDefinition((MethodDefinitionHandle)constructor).GetDeclaringType();
                    return IsOpenApiOutputDefinition(reader, declaring);
                }
            default:
                return false;
        }
    }

    private static bool IsOpenApiOutputDefinition(MetadataReader reader, TypeDefinitionHandle handle)
    {
        var type = reader.GetTypeDefinition(handle);
        return reader.StringComparer.Equals(type.Name, AttributeName) &&
               reader.StringComparer.Equals(type.Namespace, AttributeNamespace);
    }
}
