using System;
using System.ComponentModel;

namespace Oproto.Lambda.OpenApi.Attributes
{
    /// <summary>
    ///     Carries the generated OpenAPI specification from the source generator to the build task.
    ///     Infrastructure only: do not apply this attribute in your own code.
    /// </summary>
    /// <remarks>
    ///     The source generator emits <c>[assembly: OpenApiOutput(json, "openapi.json")]</c> in every project with
    ///     OpenAPI-annotated functions, and the build task reads the JSON from it. The attribute allows one instance
    ///     per assembly, so applying it yourself fails the build with CS0579. To change where the specification is
    ///     written, set the <c>OpenApiOutputPath</c> MSBuild property.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Assembly)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class OpenApiOutputAttribute : Attribute
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="OpenApiOutputAttribute" /> class.
        /// </summary>
        /// <param name="specification">The generated OpenAPI specification as JSON.</param>
        /// <param name="outputPath">The file name the generator suggests for the specification.</param>
        public OpenApiOutputAttribute(string specification, string outputPath)
        {
            Specification = specification;
            OutputPath = outputPath;
        }

        /// <summary>
        ///     Gets the generated OpenAPI specification as JSON.
        /// </summary>
        public string Specification { get; }

        /// <summary>
        ///     Gets the file name the generator suggests for the specification. The build task writes to the
        ///     <c>OpenApiOutputPath</c> MSBuild property instead.
        /// </summary>
        public string OutputPath { get; }
    }
}
