using System.Configuration;
using System.Data;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RBSI.TestProject.Processes;
using RBSI.TestProject.ViewModels;
using RBSI.TestProject.Views;

namespace RBSI.TestProject
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private const string MutexName = "CobotJog_Mutex";
        private static readonly TimeSpan HostStopTimeout = TimeSpan.FromSeconds(2);

        private Mutex? _mutex;

        public static IHost? AppHost { get; private set; }

        public App()
        {
            AppHost = Host.CreateDefaultBuilder()
                .ConfigureServices((_, services) =>
                {
                    // === 1. 프레임워크 서비스 등록 ===

                    // === 2. Process 등록 ===
                    services.AddSingleton<MainProcess>();

                    // === 3. ViewModel 등록 ===
                    services.AddSingleton<MainViewModel>();

                    // === 4. View 등록 ===
                    // MainView
                    services.AddSingleton<MainView>();
                })
                .Build();
        }

        protected override async void OnStartup(StartupEventArgs e)
        {
            // 중복 실행 방지
            _mutex = new Mutex(true, MutexName, out bool isNewInstance);

            if (!isNewInstance)
            {
                MessageBox.Show("이미 프로그램이 실행 중입니다.");
                Shutdown();
                return;
            }

            base.OnStartup(e);

            try
            {
                // 호스트 시작
                await AppHost!.StartAsync();

                // 상태 머신 초기화 (두 세트 IDLE 진입)
                //await AppHost.Services.GetRequiredService<MainProcess>().InitializeAsync();

                // 메인 화면 띄우기
                MainWindow = AppHost.Services.GetRequiredService<MainView>();
                MainWindow.Show();
            }
            catch (Exception ex)
            {
                await DisposeHostAsync();
                MessageBox.Show($"프로그램 시작 에러 : {ex.Message}");
                Shutdown();
            }
        }

        protected override async void OnExit(ExitEventArgs e)
        {
            await DisposeHostAsync();
            _mutex?.Dispose(); // Mutex 해제
            base.OnExit(e);
        }

        private static async Task DisposeHostAsync()
        {
            if (AppHost == null)
            {
                return;
            }

            try
            {
                await AppHost.StopAsync(HostStopTimeout);
            }
            catch
            {
            }

            try
            {
                if (AppHost is IAsyncDisposable asyncDisposableHost)
                {
                    await asyncDisposableHost.DisposeAsync();
                }
                else
                {
                    AppHost.Dispose();
                }
            }
            catch
            {
            }
            finally
            {
                AppHost = null;
            }
        }


    }
}