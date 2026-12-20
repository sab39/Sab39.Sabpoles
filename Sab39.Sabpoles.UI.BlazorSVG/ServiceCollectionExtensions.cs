using Sab39.Sabric.UI.BlazorSVG;

using Microsoft.Extensions.DependencyInjection;

namespace Sab39.Sabpoles.UI.BlazorSVG;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers what this frontend needs in order to draw a game.
        /// </summary>
        /// <remarks>
        /// There is no AddSabpolesGame beside it, because nothing in the engine wants registering
        /// yet - the world is what the session builds.
        ///
        /// The generated <c>AddGameObjectViews()</c> cannot be folded in here. It is emitted into
        /// whichever project declares the partial that asks for it, and that cannot be this one:
        /// the Blazor view components it registers are generated in this project too, and a
        /// generator cannot read another generator's output from the same compilation.
        /// </remarks>
        public IServiceCollection AddSabpolesUI()
            => services.AddGameObjectViewResolver();
    }
}
