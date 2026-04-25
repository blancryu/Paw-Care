using Microsoft.Extensions.DependencyInjection;

namespace PawApp
{
    public partial class App : Application
    {
        private readonly IServiceProvider _serviceProvider;

        public App(IServiceProvider serviceProvider)
        {
            InitializeComponent();
            _serviceProvider = serviceProvider;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var shell = ActivatorUtilities.CreateInstance<AppShell>(_serviceProvider);
            return new Window(shell);
        }
    }
}