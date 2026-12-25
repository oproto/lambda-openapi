using System;

namespace Oproto.Lambda.OpenApi.Attributes
{
    /// <summary>
    ///     Makes the specification of this project define the external schemas, so the project owns them.
    /// </summary>
    /// <remarks>
    ///     Other projects reference a type marked with <see cref="OpenApiExternalAttribute" /> without defining it.
    ///     A project with this attribute defines it. The specification then contains the schema of every non-generic
    ///     external type that the project can see:
    ///     <list type="bullet">
    ///         <item>types of this project and of the referenced assemblies marked with <see cref="OpenApiExternalAttribute" />,</item>
    ///         <item>types listed with <see cref="OpenApiExternalTypeAttribute" /> in this project.</item>
    ///     </list>
    ///     The project needs no functions: its specification can have no paths. Give the specification to the merge
    ///     like the one of any other source.
    /// </remarks>
    /// <example>
    ///     <code>
    ///     [assembly: OpenApiSchemaSet]
    ///     </code>
    /// </example>
    [AttributeUsage(AttributeTargets.Assembly)]
    public class OpenApiSchemaSetAttribute : Attribute
    {
    }
}
