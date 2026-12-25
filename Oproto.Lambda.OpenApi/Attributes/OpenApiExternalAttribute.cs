using System;

namespace Oproto.Lambda.OpenApi.Attributes
{
    /// <summary>
    ///     Marks a type as external: another source defines its schema, so this specification references it
    ///     without defining it.
    /// </summary>
    /// <remarks>
    ///     A property or response of this type is emitted as <c>$ref: #/components/schemas/{Name}</c>, the members of
    ///     the type are not visited, and the name is listed in the document-level extension
    ///     <c>x-external-schemas</c>. The merge tool resolves the name against the one source that defines it.
    ///     The specification of a project that uses an external type is not complete on its own.
    ///     The schema name defaults to the name the generator gives the type (a generic type includes its type
    ///     arguments, for example <c>OptionalOfDecimal</c>). For a generic type, <see cref="Name" /> replaces the
    ///     part before <c>Of</c>.
    /// </remarks>
    /// <example>
    ///     <code>
    ///     [OpenApiExternal]
    ///     public class Contact { ... }
    ///     </code>
    /// </example>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Interface)]
    public class OpenApiExternalAttribute : Attribute
    {
        /// <summary>
        ///     Initializes the attribute with the default schema name.
        /// </summary>
        public OpenApiExternalAttribute()
        {
        }

        /// <summary>
        ///     Initializes the attribute with an explicit schema name.
        /// </summary>
        /// <param name="name">The schema name.</param>
        public OpenApiExternalAttribute(string name)
        {
            Name = name;
        }

        /// <summary>
        ///     The schema name. When null, the generator derives it from the type.
        /// </summary>
        public string Name { get; set; }
    }

    /// <summary>
    ///     Marks a type from another assembly as external, for a type whose source cannot carry
    ///     <see cref="OpenApiExternalAttribute" />.
    /// </summary>
    /// <remarks>
    ///     Use an unbound generic type (<c>typeof(Optional&lt;&gt;)</c>) to mark every construction of it.
    /// </remarks>
    /// <example>
    ///     <code>
    ///     [assembly: OpenApiExternalType(typeof(Contact))]
    ///     </code>
    /// </example>
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    public class OpenApiExternalTypeAttribute : Attribute
    {
        /// <summary>
        ///     Initializes the attribute.
        /// </summary>
        /// <param name="type">The external type.</param>
        public OpenApiExternalTypeAttribute(Type type)
        {
            Type = type;
        }

        /// <summary>
        ///     The external type.
        /// </summary>
        public Type Type { get; }

        /// <summary>
        ///     The schema name. When null, the generator derives it from the type.
        /// </summary>
        public string Name { get; set; }
    }
}
