using System;

namespace Oproto.Lambda.OpenApi.Attributes
{
    /// <summary>
    ///     Marks a generic type with one type argument as a value wrapper: the specification describes a property of
    ///     this type as the type argument, and the property is never required.
    /// </summary>
    /// <remarks>
    ///     Use it for a type that adds "may be omitted" to a value, such as <c>Patch&lt;T&gt;</c> for partial updates.
    ///     The property keeps the nullability of the type argument, so <c>Patch&lt;string?&gt;</c> allows an omitted
    ///     property, <c>null</c> and a string. The wrapper has no schema of its own and its members are not visited.
    ///     The library only describes the wire format and does not change serialization: the JSON converter of the
    ///     application reads an omitted property as "not set". A generic type with another number of type arguments
    ///     is not unwrapped and is reported as a warning.
    /// </remarks>
    /// <example>
    ///     <code>
    ///     [OpenApiValueWrapper]
    ///     public readonly struct Patch&lt;T&gt; { ... }
    ///     </code>
    /// </example>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
    public class OpenApiValueWrapperAttribute : Attribute
    {
    }

    /// <summary>
    ///     Marks a type from another assembly as a value wrapper, for a type whose source cannot carry
    ///     <see cref="OpenApiValueWrapperAttribute" />.
    /// </summary>
    /// <remarks>
    ///     Use an unbound generic type (<c>typeof(Patch&lt;&gt;)</c>).
    /// </remarks>
    /// <example>
    ///     <code>
    ///     [assembly: OpenApiValueWrapperType(typeof(Patch&lt;&gt;))]
    ///     </code>
    /// </example>
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    public class OpenApiValueWrapperTypeAttribute : Attribute
    {
        /// <summary>
        ///     Initializes the attribute.
        /// </summary>
        /// <param name="type">The unbound generic wrapper type.</param>
        public OpenApiValueWrapperTypeAttribute(Type type)
        {
            Type = type;
        }

        /// <summary>
        ///     The wrapper type.
        /// </summary>
        public Type Type { get; }
    }
}
